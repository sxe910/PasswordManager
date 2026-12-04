using System;
using System.Windows;

namespace SlaptazodziuTvarkykle
{
    public partial class SlaptazodzioAtkurimas : Window
    {
        private readonly PasswordManager _manager;

        // konstruktorius  reikalauja perduoti aktyvu PasswordManager
        public SlaptazodzioAtkurimas(PasswordManager manager)
        {
            InitializeComponent();
            _manager = manager;
        }


        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            string dabartinisSlaptazodis = MasterPasswordTextBox.Password; // Kadangi XAML panaudojai PasswordBox
            string naujasSlaptazodis = NewPasswordBox.Password;
            string pakartotasSlaptazodis = ConfirmPasswordBox.Password;


            if (string.IsNullOrWhiteSpace(dabartinisSlaptazodis) ||
                string.IsNullOrWhiteSpace(naujasSlaptazodis) ||
                string.IsNullOrWhiteSpace(pakartotasSlaptazodis))
            {
                MessageBox.Show("Prašome užpildyti visus laukus!", "Validacija", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (naujasSlaptazodis != pakartotasSlaptazodis)
            {
                MessageBox.Show("Naujas slaptažodis ir jo pakartojimas nesutampa.", "Validacija", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {

                bool pavyko = _manager.ChangeMasterPassword(dabartinisSlaptazodis, naujasSlaptazodis);

                if (pavyko)
                {
                    MessageBox.Show("Meistro slaptažodis sėkmingai pakeistas! Nuo šiol naudokite jį.", "Sėkmė", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.DialogResult = true;
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Neteisingas dabartinis meistro slaptažodis!", "Klaida", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Nepavyko pakeisti slaptažodžio: {ex.Message}", "Sistemos Klaida", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}