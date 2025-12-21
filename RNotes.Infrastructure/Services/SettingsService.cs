using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using RNotes.Core.Interfaces;
using RNotes.Core.Models;
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace RNotes.Infrastructure.Services
{
    public class SettingsService : ISettingsService
    {
        private readonly string _defaultConnectionString;
        private readonly string _settingsFilePath;
        private readonly string _settingsDirectory;
        private UserSettings _userSettings;

        public SettingsService(IConfiguration configuration)
        {
            _defaultConnectionString = configuration.GetConnectionString("DefaultConnection")
                                      ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found in appsettings.json");

            _settingsDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RNotes");
            _settingsFilePath = Path.Combine(_settingsDirectory, "user.settings.json");

            _userSettings = LoadSettings();
        }

        private UserSettings LoadSettings()
        {
            try
            {
                Directory.CreateDirectory(_settingsDirectory);

                if (File.Exists(_settingsFilePath))
                {
                    string json = File.ReadAllText(_settingsFilePath);
                    var settings = JsonSerializer.Deserialize<UserSettings>(json);

                    if (settings != null)
                    {
                        if (string.IsNullOrEmpty(settings.Theme))
                        {
                            settings.Theme = "Dark";
                        }
                        return settings;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not load user settings: {ex.Message}");
            }
            return new UserSettings { Theme = "Dark" };
        }

        private async Task SaveSettingsAsync()
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(_userSettings, options);
                await File.WriteAllTextAsync(_settingsFilePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not save user settings: {ex.Message}");
                throw;
            }
        }

        public string GetConnectionString()
        {
            return !string.IsNullOrEmpty(_userSettings.ConnectionString)
                ? _userSettings.ConnectionString
                : _defaultConnectionString;
        }

        public string GetMasterConnectionString()
        {
            var builder = new SqlConnectionStringBuilder(GetConnectionString())
            {
                InitialCatalog = "master"
            };
            return builder.ConnectionString;
        }

        public async Task SaveConnectionStringAsync(string connectionString)
        {
            _userSettings.ConnectionString = connectionString;
            await SaveSettingsAsync();
        }

        public string GetSettingsFilePath()
        {
            return _settingsFilePath;
        }

        public string GetTheme()
        {
            return _userSettings.Theme;
        }

        public async Task SaveThemeAsync(string themeName)
        {
            _userSettings.Theme = themeName;
            await SaveSettingsAsync();
        }
    }
}