using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32; 

namespace SlaptazodziuTvarkykle
{
    public partial class NustatymuLangas : Window
    {
        private readonly PasswordManager _manager;

        //konstruktorius  reikalauja perduoti aktyvu PasswordManager
        public NustatymuLangas(PasswordManager manager)
        {
            InitializeComponent();
            _manager = manager;

        }



        // meistro slaptazodzio keitimas
        private void ChangeMasterPasswordButton_Click(object sender, RoutedEventArgs e)
        {
            SlaptazodzioAtkurimas langas = new SlaptazodzioAtkurimas(_manager);
            if (langas.ShowDialog() == true)
            {
                this.DialogResult = true;
                this.Close();
            }

        }

        // atsargines kopijos eksportavimas
        private void ExportBackupButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "Atsarginė kopija (*.bak)|*.bak|Visi failai (*.*)|*.*",
                    FileName = $"Atsarginekopija_{DateTime.Now:yyyyMMdd}",
                    Title = "Eksportuoti duomenų atsarginę kopiją"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    // cia kvieciame  manageri arba nukopijuojame vault.dat failą į pasirinktą vietą
                     System.IO.File.Copy("vault.dat", saveFileDialog.FileName, true);

                    MessageBox.Show("Atsarginė kopija sėkmingai eksportuota!",
                                    "Sėkmė", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Nepavyko eksportuoti atsarginės kopijos: {ex.Message}",
                                "Klaida", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
           
            string autoLockTime = ((ComboBoxItem)AutoLockComboBox.SelectedItem).Content.ToString();
            string clearClipboardTime = ((ComboBoxItem)ClearClipboardComboBox.SelectedItem).Content.ToString();

            if (clearClipboardTime.Contains("15 sek"))
            {
                AppSettings.ClipboardTimeoutMs = 15000;
            }
            else if (clearClipboardTime.Contains("30 sek"))
            {
                AppSettings.ClipboardTimeoutMs = 30000;
            }
            else if (clearClipboardTime.Contains("1 min"))
            {
                AppSettings.ClipboardTimeoutMs = 60000;
            }
            if (autoLockTime.Contains("Niekada")) AppSettings.AutoLockTimeoutMs = 0;
            else if (autoLockTime.Contains("1 min")) AppSettings.AutoLockTimeoutMs = 60000;      // 1 min
            else if (autoLockTime.Contains("5 min")) AppSettings.AutoLockTimeoutMs = 300000;     // 5 min
            else if (autoLockTime.Contains("15 min")) AppSettings.AutoLockTimeoutMs = 900000;    // 15 min


            MessageBox.Show($"Nustatymai sėkmingai išsaugoti!\n• Užsirakinimas: {autoLockTime}\n• Iškarpinė: {clearClipboardTime}\n•",
                            "Nustatymai", MessageBoxButton.OK, MessageBoxImage.Information);

            this.DialogResult = true;
            this.Close();
        }

       
        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}