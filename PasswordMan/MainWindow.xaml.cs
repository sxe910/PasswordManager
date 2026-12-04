using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace SlaptazodziuTvarkykle
{
    public partial class MainWindow : Window
    {
        private readonly PasswordManager _manager;
        private DispatcherTimer _activetime;

        // konstruktorius  reikalauja perduoti aktyvu PasswordManager
        public MainWindow(PasswordManager manager)
        {
            InitializeComponent();
            _manager = manager;

            this.PreviewMouseMove += MainWindow_PreviewMouseMove;
            this.PreviewKeyDown += MainWindow_PreviewKeyDown;

            RefreshGrid();
            SetupActivityTimer(); 
        }

        private void SetupActivityTimer()
        {
            if (_activetime == null)
            {
                _activetime = new DispatcherTimer();
                _activetime.Tick += ActivityTimer_Tick;
            }

            _activetime.Stop();

            if (AppSettings.AutoLockTimeoutMs > 0)
            {
                _activetime.Interval = TimeSpan.FromMilliseconds(AppSettings.AutoLockTimeoutMs);
                _activetime.Start();
            }
        }

        private void ActivityTimer_Tick(object sender, EventArgs e)
        {
            _activetime.Stop(); // stabdome laikmati
            LockApplication();     // uzrakiname programa
        }

        private void MainWindow_PreviewMouseMove(object sender, System.Windows.Input.MouseEventArgs e) => ResetActivityTimer();
        private void MainWindow_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e) => ResetActivityTimer();

        private void ResetActivityTimer()
        {
            if (AppSettings.AutoLockTimeoutMs > 0 && _activetime != null)
            {
                _activetime.Stop();
                _activetime.Start(); 
            }
        }

        private void LockApplication()
        {
            PasswordsDataGrid.ItemsSource = null;
            _manager.LockVault();

            MessageBox.Show("Programa užsirakina dėl neaktyvumo!", "Saugumas", MessageBoxButton.OK, MessageBoxImage.Warning);

            this.Hide(); // Paslepiame pagrindinį langą


            AtrakinimoLangas loginLangas = new AtrakinimoLangas(_manager);

            if (loginLangas.ShowDialog() == true)
            {

                this.Show();          // vel parodome pagrindini langa
                RefreshGrid();        // is naujo užkrauname duomenis
                SetupActivityTimer();
            }
            else
            {

                Application.Current.Shutdown();
            }
        }

        private void RefreshGrid()
        {
            if (PasswordsDataGrid != null && _manager != null)
            {
                PasswordsDataGrid.ItemsSource = null;
                PasswordsDataGrid.ItemsSource = _manager.GetAll();
            }
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (PasswordsDataGrid != null && _manager != null)
            {
                PasswordsDataGrid.ItemsSource = _manager.Search(SearchTextBox.Text);
            }
        }

        // filtravimas pagal kategorijas
        private void CategoryListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_manager == null || CategoryListBox.SelectedItem == null || PasswordsDataGrid == null) return;

            var selectedItem = (ListBoxItem)CategoryListBox.SelectedItem;
            string category = selectedItem.Content.ToString();

            PasswordsDataGrid.ItemsSource = _manager.GetByCategory(category);
        }


        private async void PasswordBlock_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var textBlock = sender as TextBlock;
            var entry = textBlock?.DataContext as PasswordEntry;

            if (entry != null)
            {
                try
                {
                    string plainPassword = _manager.GetPlainPassword(entry);
                    Clipboard.SetText(plainPassword);


                    int sekundes = AppSettings.ClipboardTimeoutMs / 1000;
                    MessageBox.Show($"„{entry.Title}“ slaptažodis nukopijuotas! Saugumo sumetimais jis bus ištrintas iš atminties po {sekundes} sek.", "Sėkmė", MessageBoxButton.OK, MessageBoxImage.Information);



                    await Task.Delay(AppSettings.ClipboardTimeoutMs);

                    // patikriname, ar iskarpineje vis dar yra butent tas slaptazodis, kuri nukopijavome
                    if (Clipboard.GetText() == plainPassword)
                    {
                        Clipboard.Clear(); 
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Nepavyko nukopijuoti slaptažodžio: {ex.Message}", "Klaida", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {

            PridejimoLangas langas = new PridejimoLangas(_manager);
            if (langas.ShowDialog() == true)
            {

                RefreshGrid();
            }

        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            var selectedEntry = PasswordsDataGrid.SelectedItem as PasswordEntry;
            if (selectedEntry == null)
            {
                MessageBox.Show("Pasirinkite įrašą trynimui.", "Pastaba", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Ar tikrai norite ištrinti {selectedEntry.Title}?", "Patvirtinimas", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                _manager.DeleteEntry(selectedEntry.Id);
                RefreshGrid();
            }
        }

        private void PasswordsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
        private void SettingsButton_Click(object sender, EventArgs e)
        {
            NustatymuLangas langas = new NustatymuLangas(_manager);
            if(langas.ShowDialog() == true)
            {
                SetupActivityTimer();
            }

        }

        private void GenSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            GeneratoriausNustatymai generatorius = new GeneratoriausNustatymai();
            if (generatorius.ShowDialog() == true)
            {
                RefreshGrid();
            }
        }

    }
}

