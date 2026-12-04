using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

public class PasswordEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; }        // Pavadinimas (pvz., Gmail) 
    public string Username { get; set; }     // Vartotojo vardas 
    public string Url { get; set; }          // Nuoroda 
    public string Category { get; set; }     // Kategorija

    // Užšifruoti duomenys 
    public byte[] EncryptedPasswordBytes { get; set; }
    public byte[] Rand { get; set; }
    public byte[] Tag { get; set; }


    /// Uzkoduoja slaptazodi ir issaugo ji baitu pavidalu.
    public void EncryptAndSetPassword(string plainPassword, byte[] encryptionKey)
    {
        if (string.IsNullOrEmpty(plainPassword)) return;

        byte[] plaintextBytes = Encoding.UTF8.GetBytes(plainPassword);

        Rand = RandomNumberGenerator.GetBytes(12);  
        Tag = new byte[16]; // 128-bit Tag
        EncryptedPasswordBytes = new byte[plaintextBytes.Length];

        using (var aesGcm = new AesGcm(encryptionKey, 16))
        {
            aesGcm.Encrypt(Rand, plaintextBytes, EncryptedPasswordBytes, Tag);
        }
    }


    /// issifruoja slaptazodi tik tada,kai jo prireikia.
    public string DecryptPassword(byte[] encryptionKey)
    {
        if (EncryptedPasswordBytes == null) return string.Empty;

        byte[] decryptedBytes = new byte[EncryptedPasswordBytes.Length];

        using (var aesGcm = new AesGcm(encryptionKey, 16))
        {
            aesGcm.Decrypt(Rand, EncryptedPasswordBytes, Tag, decryptedBytes);
        }

        return Encoding.UTF8.GetString(decryptedBytes);
    }
}


public class SecureStorageService
{
    private const int SaltSize = 16;       // 128 bitų druska
    private const int Rand = 12;      // 96 bitų AES-GCM Rand
    private const int TagSize = 16;        // 128 bitų AES-GCM Tag
    public const int Pbkdf2Iterations = 600000;

    public byte[] DeriveKey(string masterPassword, byte[] salt)
    {
        return Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(masterPassword),
            salt,
            Pbkdf2Iterations,
            HashAlgorithmName.SHA256,
            32 // 256-bit raktas
        );
    }

    public void SaveEntries(string filePath, List<PasswordEntry> entries, byte[] key, byte[] salt)
    {
        string json = JsonSerializer.Serialize(entries);
        byte[] plaintextBytes = Encoding.UTF8.GetBytes(json);

        byte[] rand = RandomNumberGenerator.GetBytes(Rand);
        byte[] tag = new byte[TagSize];
        byte[] ciphertext = new byte[plaintextBytes.Length];

        using (var aesGcm = new AesGcm(key, TagSize))
        {
            aesGcm.Encrypt(rand, plaintextBytes, ciphertext, tag);
        }

        using (var fileStream = File.Create(filePath))
        using (var writer = new BinaryWriter(fileStream))
        {
            writer.Write(salt);
            writer.Write(rand);
            writer.Write(tag);
            writer.Write(ciphertext.Length);
            writer.Write(ciphertext);
        }
    }

    public List<PasswordEntry> LoadEntries(string filePath, byte[] key)
    {
        if (!File.Exists(filePath)) return new List<PasswordEntry>();

        try
        {
            byte[] salt, rand, tag, ciphertext;

            using (var fileStream = File.OpenRead(filePath))
            using (var reader = new BinaryReader(fileStream))
            {
                salt = reader.ReadBytes(SaltSize);
                rand = reader.ReadBytes(Rand);
                tag = reader.ReadBytes(TagSize);
                int ciphertextLength = reader.ReadInt32();
                ciphertext = reader.ReadBytes(ciphertextLength);
            }

            byte[] decryptedBytes = new byte[ciphertext.Length];

            using (var aesGcm = new AesGcm(key, TagSize))
            {
                aesGcm.Decrypt(rand, ciphertext, tag, decryptedBytes);
            }

            string json = Encoding.UTF8.GetString(decryptedBytes);
            return JsonSerializer.Deserialize<List<PasswordEntry>>(json) ?? new List<PasswordEntry>();
        }
        catch (CryptographicException)
        {
            throw new UnauthorizedAccessException("Neteisingas pagrindinis slaptažodis arba failas sugadintas.");
        }
    }
}

public class PasswordManager
{
    private List<PasswordEntry> _entries = new List<PasswordEntry>();
    private readonly SecureStorageService _storageService = new SecureStorageService();
    private const string DbFilePath = "vault.dat";

    private byte[] _sessionKey;
    private byte[] _vaultSalt;

    public int FailedAttempts { get; private set; } = 0;
    public bool IsLockedOut => FailedAttempts >= 5;

    public bool UnlockVault(string masterPassword)
    {
        if (IsLockedOut) throw new InvalidOperationException("Programa užblokuota dėl per daug neteisingų bandymų.");

        if (!File.Exists(DbFilePath))
        {
            _vaultSalt = RandomNumberGenerator.GetBytes(16);
            _sessionKey = _storageService.DeriveKey(masterPassword, _vaultSalt);

            _entries = new List<PasswordEntry>();
            SaveAll();
            FailedAttempts = 0;
            return true;
        }

        try
        {
            
            using (var stream = File.OpenRead(DbFilePath))
            {
                _vaultSalt = new byte[16];
                stream.Read(_vaultSalt, 0, 16);
            }

            _sessionKey = _storageService.DeriveKey(masterPassword, _vaultSalt);
            _entries = _storageService.LoadEntries(DbFilePath, _sessionKey);

            FailedAttempts = 0;
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            FailedAttempts++;
            throw;
        }
    }

    public void LockVault()
    {
        _entries.Clear();
        if (_sessionKey != null)
        {
            Array.Clear(_sessionKey, 0, _sessionKey.Length);
            _sessionKey = null;
        }
        if (_vaultSalt != null)
        {
            Array.Clear(_vaultSalt, 0, _vaultSalt.Length);
            _vaultSalt = null;
        }
    }


    public void AddEntry(PasswordEntry entry, string plainPassword)
    {
        if (_sessionKey == null) throw new InvalidOperationException("Seifas užrakintas.");

        entry.EncryptAndSetPassword(plainPassword, _sessionKey);
        _entries.Add(entry);
        SaveAll();
    }

    public void UpdateEntry(PasswordEntry updatedEntry, string newPlainPassword = null)
    {
        if (_sessionKey == null) throw new InvalidOperationException("Seifas užrakintas.");

        var index = _entries.FindIndex(e => e.Id == updatedEntry.Id);
        if (index != -1)
        {
            if (!string.IsNullOrEmpty(newPlainPassword))
            {
                updatedEntry.EncryptAndSetPassword(newPlainPassword, _sessionKey);
            }
            else
            {
                updatedEntry.EncryptedPasswordBytes = _entries[index].EncryptedPasswordBytes;
                updatedEntry.Rand = _entries[index].Rand;
                updatedEntry.Tag = _entries[index].Tag;
            }

            _entries[index] = updatedEntry;
            SaveAll();
        }
    }

    public void DeleteEntry(Guid id)
    {
        _entries.RemoveAll(e => e.Id == id);
        SaveAll();
    }

    public List<PasswordEntry> GetAll() => _entries;

    public List<PasswordEntry> Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return _entries;

        return _entries.Where(e =>
            (e.Title != null && e.Title.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
            (e.Username != null && e.Username.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
            (e.Url != null && e.Url.Contains(query, StringComparison.OrdinalIgnoreCase))
        ).ToList();
    }

    public List<PasswordEntry> GetByCategory(string category)
    {
        if (string.IsNullOrEmpty(category) || category == "Visi") return _entries;
        return _entries.Where(e => e.Category == category).ToList();
    }

    public string GetPlainPassword(PasswordEntry entry)
    {
        if (_sessionKey == null) throw new InvalidOperationException("Seifas užrakintas.");
        return entry.DecryptPassword(_sessionKey);
    }

    private void SaveAll()
    {
        if (_sessionKey == null || _vaultSalt == null) return;
        _storageService.SaveEntries(DbFilePath, _entries, _sessionKey, _vaultSalt);
    }
    public bool ChangeMasterPassword(string oldPassword, string newPassword)
    {
        if (_sessionKey == null || _vaultSalt == null)
            throw new InvalidOperationException("Seifas užrakintas. Negalima pakeisti slaptažodžio.");


        var testOldKey = _storageService.DeriveKey(oldPassword, _vaultSalt);


        if (!System.Collections.StructuralComparisons.StructuralEqualityComparer.Equals(testOldKey, _sessionKey))
        {
            return false; 
        }

        try
        {

            var laikinaiIsšifruotiSlaptazodziai = new List<string>();
            foreach (var entry in _entries)
            {
                laikinaiIsšifruotiSlaptazodziai.Add(entry.DecryptPassword(_sessionKey));
            }


            var newKey = _storageService.DeriveKey(newPassword, _vaultSalt);

            _sessionKey = newKey;


            for (int i = 0; i < _entries.Count; i++)
            {
                _entries[i].EncryptAndSetPassword(laikinaiIsšifruotiSlaptazodziai[i], _sessionKey);
            }


            SaveAll();

            return true; 
        }
        catch
        {
            _sessionKey = testOldKey;
            throw;
        }
    }
}
public class PasswordGeneratorService
{
    // konfiguravimo rinktys
    private const string Lowercase = "abcdefghijklmnopqrstuvwxyz";
    private const string Uppercase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private const string Digits = "0123456789";
    private const string Special = "!@#$%^&*()_-+=<>?/";

    public string Generate(int length, bool useUpper, bool useDigits, bool useSpecial)
    {
        if (length < 4)
            throw new ArgumentException("Slaptažodis turi būti bent 4 simbolių ilgio.");

        StringBuilder charPool = new StringBuilder(Lowercase);
        StringBuilder password = new StringBuilder();


        if (useUpper)
        {
            charPool.Append(Uppercase);
            password.Append(Uppercase[RandomNumberGenerator.GetInt32(Uppercase.Length)]);
        }
        if (useDigits)
        {
            charPool.Append(Digits);
            password.Append(Digits[RandomNumberGenerator.GetInt32(Digits.Length)]);
        }
        if (useSpecial)
        {
            charPool.Append(Special);
            password.Append(Special[RandomNumberGenerator.GetInt32(Special.Length)]);
        }


        while (password.Length < length)
        {
            int index = RandomNumberGenerator.GetInt32(charPool.Length);
            password.Append(charPool[index]);
        }


        return ShuffleString(password.ToString());
    }


    public int CheckStrength(string password)
    {
        if (string.IsNullOrEmpty(password)) return 0;

        int score = 0;


        if (password.Length >= 8) score++;
        if (password.Length >= 14) score++; 
        if (Regex.IsMatch(password, @"[A-Z]")) score++;
        if (Regex.IsMatch(password, @"[0-9]")) score++;
        if (Regex.IsMatch(password, @"[^a-zA-Z0-9]")) score++;


        return Math.Min(score, 4);
    }

    //dar labiau sumaisome slaptazodi
    private string ShuffleString(string str)
    {
        char[] array = str.ToCharArray();
        int n = array.Length;
        while (n > 1)
        {
            n--;
            int k = RandomNumberGenerator.GetInt32(n + 1);
            var value = array[k];
            array[k] = array[n];
            array[n] = value;
        }
        return new string(array);
    }
}