using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SlaptazodziuTvarkykle
{
    public partial class PridejimoLangas : Window
    {
        private readonly PasswordManager _manager;
        private readonly PasswordGeneratorService _generator = new PasswordGeneratorService();

        // konstruktorius  reikalauja perduoti aktyvu PasswordManager
        public PridejimoLangas(PasswordManager manager)
        {
            InitializeComponent();
            _manager = manager;


            PasswordTextBox.TextChanged += PasswordTextBox_TextChanged;
        }

        
        private void GenerateButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                //generuojame saugu 16 simbolių slaptazodi (Didziosios, Skaiciai, Spec. simboliai)
                string saugusSlaptazodis = _generator.Generate(16, true, true, true);
                PasswordTextBox.Text = saugusSlaptazodis;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Nepavyko sugeneruoti slaptažodžio: {ex.Message}", "Klaida", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // slaptažodžio stiprumo tikrinimas realiuoju laiku
        private void PasswordTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string tekstas = PasswordTextBox.Text;

            if (string.IsNullOrEmpty(tekstas))
            {
                StrengthTextBlock.Text = "Stiprumas: Įveskite slaptažodį";
                StrengthTextBlock.Foreground = Brushes.Gray;
                return;
            }

            int score = _generator.CheckStrength(tekstas);

            switch (score)
            {
                case 0:
                case 1:
                    StrengthTextBlock.Text = "Stiprumas: Labai silpnas ❌";
                    StrengthTextBlock.Foreground = Brushes.Red;
                    break;
                case 2:
                    StrengthTextBlock.Text = "Stiprumas: Vidutinis ⚠️";
                    StrengthTextBlock.Foreground = Brushes.Orange;
                    break;
                case 3:
                    StrengthTextBlock.Text = "Stiprumas: Stiprus  Mano slaptažodis yra stiprus.";
                    StrengthTextBlock.Foreground = Brushes.Green;
                    break;
                case 4:
                    StrengthTextBlock.Text = "Stiprumas: Nenulaužiamas! 🔒";
                    StrengthTextBlock.Foreground = Brushes.DarkGreen;
                    break;
            }
        }

        // duomenu issaugojimo mygtukas
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TitleTextBox.Text))
            {
                MessageBox.Show("Prašome įvesti įrašo pavadinimą (pvz., Gmail).", "Validacija", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(PasswordTextBox.Text))
            {
                MessageBox.Show("Slaptažodžio laukas negali būti tuščias.", "Validacija", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                
                var naujasIrasas = new PasswordEntry
                {
                    Title = TitleTextBox.Text.Trim(),
                    Username = UsernameTextBox.Text.Trim(),
                    Url = UrlTextBox.Text.Trim(),
                    Category = ((ComboBoxItem)CategoryComboBox.SelectedItem).Content.ToString()
                };

                _manager.AddEntry(naujasIrasas, PasswordTextBox.Text);


                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Klaida išsaugant įrašą: {ex.Message}", "Sistemos Klaida", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}