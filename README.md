# PasswordManager
A Windows desktop password manager written in **C#, WPF and .NET 8**. Credentials are kept in a local, encrypted vault protected by a master password.

## Features
- Encrypted local vault (AES-256-GCM) unlocked with a master password
- Add and delete entries (title, username, URL, category, password)
- Search by title, username or URL, and filter by category
- Password generator with configurable length, uppercase letters, digits and symbols, plus a strength score
- Clipboard auto-clear after 15 seconds, 30 seconds or 1 minute
- Auto-lock after 1, 5 or 15 minutes of inactivity
- Lockout after 5 failed unlock attempts
- Master password change (re-encrypts the whole vault)
- Backup export of the encrypted vault file

## Getting started
**Requirements:** Windows 10/11 and the [.NET 8 SDK]
Clone the Repo
cd PasswordManager
dotnet run --project PasswordMan

On first launch there is no vault yet: the password you enter becomes the master password and a `vault.dat` file is created in the app's working directory. There is no password recovery, so choose a master password you will remember.

## Limitations
- Windows only, because the UI uses WPF
- No unit tests yet

