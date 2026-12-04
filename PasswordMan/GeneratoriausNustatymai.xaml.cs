using System;
using System.Windows;
using System.Windows.Media;

namespace SlaptazodziuTvarkykle
{
    public partial class GeneratoriausNustatymai : Window
    {
        // Naudojame  PasswordClasses jau esanti metoda
        private readonly PasswordGeneratorService _generatorService = new PasswordGeneratorService();
        private bool _isInitialized = false;

        public GeneratoriausNustatymai()
        {
            InitializeComponent();
            _isInitialized = true;

            // Sugeneruojame pirmaji slaptažodi tik atidarius langa
            GeneruotiSlaptažodį();
        }

        // Pagrindinis metodas, kuris surenka nustatymus ir kreipiasi i servisa
        private void GeneruotiSlaptažodį()
        {
            if (!_isInitialized) return;

            int ilgis = (int)LengthSlider.Value;
            bool naudotiDidziasias = UpperCheckBox.IsChecked == true;
            bool naudotiSkaicius = DigitsCheckBox.IsChecked == true;
            bool naudotiSpecialius = SpecialCheckBox.IsChecked == true;

            // Atnaujiname skaiciu ekrane 
            LengthLabel.Text = ilgis.ToString();

            try
            {
                // kvieciame Generate metoda is PasswordGeneratorService
                string slaptazodis = _generatorService.Generate(ilgis, naudotiDidziasias, naudotiSkaicius, naudotiSpecialius);
                GeneratedPasswordTextBox.Text = slaptazodis;

                // Atnaujiname stiprumo indikatoriu naudojant  CheckStrength metoda
                AtnaujintiStiprumoIndikatoriu(slaptazodis);
            }
            catch (Exception ex)
            {
                // Apsauga, jei vartotojas nuimtų visas varneles
                GeneratedPasswordTextBox.Text = "Pasirinkite bent vieną taisyklę";
                StrengthLabel.Text = "Nenustatyta";
                StrengthProgressBar.Value = 0;
            }
        }

        // Vertina slaptazodzio stipruma ir keicia spalvas (nuo raudonos iki žalios)
        private void AtnaujintiStiprumoIndikatoriu(string slaptazodis)
        {
            int balas = _generatorService.CheckStrength(slaptazodis);
            StrengthProgressBar.Value = balas;

            switch (balas)
            {
                case 0:
                case 1:
                    StrengthLabel.Text = "Labai silpnas ❌";
                    StrengthLabel.Foreground = Brushes.Red;
                    StrengthProgressBar.Foreground = Brushes.Red;
                    break;
                case 2:
                    StrengthLabel.Text = "Vidutinis ⚠️";
                    StrengthLabel.Foreground = new SolidColorBrush(Color.FromRgb(230, 126, 34)); // Oranžinė
                    StrengthProgressBar.Foreground = new SolidColorBrush(Color.FromRgb(230, 126, 34));
                    break;
                case 3:
                    StrengthLabel.Text = "Stiprus  Stiprus ";
                    StrengthLabel.Foreground = new SolidColorBrush(Color.FromRgb(46, 204, 113)); // Šviesiai žalia
                    StrengthProgressBar.Foreground = new SolidColorBrush(Color.FromRgb(46, 204, 113));
                    break;
                case 4:
                    StrengthLabel.Text = "Labai saugus 🔥";
                    StrengthLabel.Foreground = new SolidColorBrush(Color.FromRgb(39, 174, 96)); // Tamsiai žalia
                    StrengthProgressBar.Foreground = new SolidColorBrush(Color.FromRgb(39, 174, 96));
                    break;
            }
        }

        private void SettingControls_Changed(object sender, RoutedEventArgs e)
        {
            GeneruotiSlaptažodį();
        }


        private void RegenerateButton_Click(object sender, RoutedEventArgs e)
        {
            GeneruotiSlaptažodį();
        }


        private void UseButton_Click(object sender, RoutedEventArgs e)
        {
            if (StrengthProgressBar.Value > 0)
            {
                Clipboard.SetText(GeneratedPasswordTextBox.Text);
                MessageBox.Show("Slaptažodis sėkmingai nukopijuotas! Galite jį įklijuoti.", "Sėkmė", MessageBoxButton.OK, MessageBoxImage.Information);
                this.DialogResult = true;
                this.Close();
            }
        }


        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}