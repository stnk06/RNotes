using System;
using System.Windows;

namespace RNotes.App.Helpers
{
    public static class ThemeManager
    {
        private static ResourceDictionary? _currentThemeDictionary;

        public static void ApplyTheme(string themeName)
        {
            if (string.IsNullOrEmpty(themeName))
            {
                themeName = "Dark";
            }

            try
            {
                var dictionaries = Application.Current.Resources.MergedDictionaries;

                if (_currentThemeDictionary != null)
                {
                    dictionaries.Remove(_currentThemeDictionary);
                }

                string themeFileName = themeName switch
                {
                    "Light" => "LightTheme.xaml",
                    _ => "DarkTheme.xaml"
                };

                _currentThemeDictionary = new ResourceDictionary
                {
                    Source = new Uri($"Themes/{themeFileName}", UriKind.Relative)
                };

                dictionaries.Add(_currentThemeDictionary);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось применить тему: {ex.Message}", "Ошибка темы", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}