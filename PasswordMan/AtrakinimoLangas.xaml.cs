using System;
using System.Windows;

namespace SlaptazodziuTvarkykle
{
    public partial class AtrakinimoLangas : Window
    {
        private readonly PasswordManager _passwordManager;
        private readonly bool _isRelock;

        public AtrakinimoLangas() : this(null) { }

        public AtrakinimoLangas(PasswordManager? existingManager)
        {
            
            InitializeComponent();
            _isRelock = existingManager != null;
            _passwordManager = existingManager ?? new PasswordManager();
        }

        private void UnlockButton_Click(object sender, RoutedEventArgs e)
        {
            // Paslepiame senas klaidas
            ErrorTextBlock.Visibility = Visibility.Collapsed;


            string inputPassword = MasterPasswordBox.Password;

            if (string.IsNullOrWhiteSpace(inputPassword))
            {
                ShowError("Slaptažodis negali būti tuščias.");
                return;
            }

            try
            {
                // Kvieciame  back-end logika seifo atrakinimui
                bool isUnlocked = _passwordManager.UnlockVault(inputPassword);

                if (isUnlocked)
                {
                    if (_isRelock)
                    {
                        DialogResult = true;   // MainWindow carries on with the same manager
                    }
                    else
                    {
                        new MainWindow(_passwordManager).Show();
                        Close();
                    }
                }
            }
            catch (InvalidOperationException ex)
            {
                ShowError(ex.Message); 
            }
            catch (UnauthorizedAccessException)
            {
                ShowError($"Neteisingas slaptažodis arba failas sugadintas! Liko bandymų: {5 - _passwordManager.FailedAttempts}");
            }
            catch (Exception ex)
            {
                ShowError($"Sistemos klaida: {ex.Message}");
            }
        }

        private void ShowError(string message)
        {
            ErrorTextBlock.Text = message;
            ErrorTextBlock.Visibility = Visibility.Visible;
            MasterPasswordBox.Clear(); // Saugumo sumetimais isvalome lauka
        }
    }
}