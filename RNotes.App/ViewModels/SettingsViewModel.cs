using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using RNotes.Core.Interfaces;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace RNotes.App.ViewModels
{
    public partial class SettingsViewModel : ObservableObject
    {
        private readonly ISessionService _sessionService;
        private readonly IUserService _userService;
        private readonly IBackupService _backupService;
        private readonly IConfiguration _configuration;

        // --- Аккаунт ---
        [ObservableProperty]
        private string _currentUserInfo;

        // --- База данных ---
        [ObservableProperty]
        private string _connectionString;

        [ObservableProperty]
        private string _testResult;

        [ObservableProperty]
        private bool _isTesting;

        // --- Оформление ---
        public ObservableCollection<string> Themes { get; } = new() { "Yellow", "Dark", "Light" };

        [ObservableProperty]
        private string _selectedTheme = "Yellow";

        public string SettingsFilePath => Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json");


        public SettingsViewModel(
            ISessionService sessionService,
            IUserService userService,
            IBackupService backupService,
            IConfiguration configuration)
        {
            _sessionService = sessionService;
            _userService = userService;
            _backupService = backupService;
            _configuration = configuration;

            _currentUserInfo = _sessionService.CurrentUser != null
                ? $"Вы вошли как: {_sessionService.CurrentUser.Username}"
                : "Пользователь не авторизован";

            // Загружаем текущую строку подключения из конфигурации
            _connectionString = _configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
        }

        partial void OnSelectedThemeChanged(string value)
        {
            if (string.IsNullOrEmpty(value)) return;

            try
            {
                var app = Application.Current;
                if (app == null) return;


                var themeUri = new Uri($"pack://application:,,,/RNotes.App;component/Themes/{value}Theme.xaml");

                var newThemeDict = new ResourceDictionary { Source = themeUri };

                var oldThemeDict = app.Resources.MergedDictionaries.FirstOrDefault(d =>
                    d.Source != null && d.Source.OriginalString.Contains("Themes/"));

                if (oldThemeDict != null)
                {
                    app.Resources.MergedDictionaries.Remove(oldThemeDict);
                }

                app.Resources.MergedDictionaries.Add(newThemeDict);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось применить тему '{value}'. Убедитесь, что файл Themes/{value}Theme.xaml существует.\n\nОшибка: {ex.Message}",
                    "Ошибка темы", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }


        [RelayCommand]
        private async Task LogoutAsync(Window window)
        {
            if (MessageBox.Show("Вы уверены, что хотите выйти из аккаунта?", "Выход",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                try
                {
                    if (_sessionService.CurrentUser != null)
                    {
                        await _userService.LogoutAsync(_sessionService.CurrentUser.Id);
                    }

                    string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                    string filePath = Path.Combine(appData, "RNotes", "session.dat");
                    if (File.Exists(filePath))
                    {
                        File.Delete(filePath);
                    }

                    var currentExecutable = Process.GetCurrentProcess().MainModule.FileName;
                    Process.Start(currentExecutable);
                    Application.Current.Shutdown();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при выходе: {ex.Message}");
                }
            }
        }

        [RelayCommand]
        private async Task ManualBackupAsync()
        {
            try
            {
                await _backupService.PerformBackupAsync();
                MessageBox.Show("Резервная копия успешно создана!", "Бэкап", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания бэкапа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        [RelayCommand]
        private async Task TestConnectionAsync()
        {
            IsTesting = true;
            TestResult = "Подключение...";

            try
            {
                await using var connection = new SqlConnection(ConnectionString);
                await connection.OpenAsync();
                TestResult = "✅ Успешное подключение!";
            }
            catch (Exception ex)
            {
                TestResult = $"❌ Ошибка: {ex.Message}";
            }
            finally
            {
                IsTesting = false;
            }
        }

        [RelayCommand]
        private void Close(Window window)
        {
            window?.Close();
        }
    }
}