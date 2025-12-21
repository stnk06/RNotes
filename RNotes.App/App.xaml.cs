using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RNotes.App.ViewModels;
using RNotes.App.Views;
using RNotes.Core.Interfaces;
using RNotes.Infrastructure.Database;
using RNotes.Infrastructure.Services;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;

namespace RNotes.App
{
    public partial class App : Application
    {
        public static IServiceProvider ServiceProvider { get; private set; }
        private IConfiguration _configuration;

        protected async void Application_Startup(object sender, StartupEventArgs e)
        {
            this.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

            _configuration = builder.Build();

            var serviceCollection = new ServiceCollection();
            ConfigureServices(serviceCollection);

            ServiceProvider = serviceCollection.BuildServiceProvider();

            try
            {
                var dbService = ServiceProvider.GetRequiredService<IDatabaseService>();
                await dbService.InitializeDatabaseAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка инициализации БД: {ex.Message}", "Критическая ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
                return;
            }

            try
            {
                var backupService = ServiceProvider.GetRequiredService<IBackupService>();
                _ = backupService.PerformBackupAsync();
            }
            catch { }

            bool autoLoginSuccess = false;
            try
            {
                autoLoginSuccess = await TryAutoLoginAsync();
            }
            catch (Exception ex)
            {

                MessageBox.Show($"Ошибка авто-входа: {ex.Message}");
            }

            if (autoLoginSuccess)
            {
                OpenMainWindow();
            }
            else
            {
                var loginWindow = ServiceProvider.GetRequiredService<LoginWindow>();

                if (loginWindow.ShowDialog() == true)
                {
                    OpenMainWindow();
                }
                else
                {
                    Shutdown();
                }
            }
        }

        private async Task<bool> TryAutoLoginAsync()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string filePath = Path.Combine(appData, "RNotes", "session.dat");

            if (File.Exists(filePath))
            {
                string token = File.ReadAllText(filePath);
                if (!string.IsNullOrWhiteSpace(token))
                {
                    var userService = ServiceProvider.GetRequiredService<IUserService>();
                    var user = await userService.AuthenticateByTokenAsync(token);

                    if (user != null)
                    {
                        var sessionService = ServiceProvider.GetRequiredService<ISessionService>();
                        sessionService.CurrentUser = user;
                        return true;
                    }
                }
            }
            return false;
        }

        private void OpenMainWindow()
        {
            var noteEditorVm = ServiceProvider.GetRequiredService<NoteEditorViewModel>();
            this.Resources["NoteEditor"] = noteEditorVm;

            var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();

            this.MainWindow = mainWindow;
            mainWindow.Show();

            this.ShutdownMode = ShutdownMode.OnMainWindowClose;
        }

        private void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton(_configuration);
            services.AddSingleton<ISettingsService, SettingsService>();
            services.AddSingleton<ISessionService, SessionService>();
            services.AddSingleton<IUserService, UserService>();
            services.AddSingleton<IDatabaseService, DatabaseService>();
            services.AddSingleton<IBackupService, BackupService>();
            services.AddSingleton<IAutoClassificationService, AutoClassificationService>();
            services.AddSingleton<MainViewModel>();

            services.AddSingleton(provider =>
            {
                var dbService = provider.GetRequiredService<IDatabaseService>();
                var classificationService = provider.GetRequiredService<IAutoClassificationService>();
                var lazyMainViewModel = new Lazy<MainViewModel>(() => provider.GetRequiredService<MainViewModel>());
                return new NoteEditorViewModel(dbService, lazyMainViewModel, classificationService);
            });

            services.AddTransient<MainWindow>();
            services.AddTransient<LoginWindow>();
            services.AddTransient<SettingsWindow>();
            services.AddTransient<SettingsViewModel>();
        }
    }
}