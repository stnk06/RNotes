using RNotes.Core.Interfaces;
using System;
using System.IO;
using System.Windows;

namespace RNotes.App.Views
{
    public partial class LoginWindow : Window
    {
        private readonly IUserService _userService;
        private readonly ISessionService _sessionService;

        private bool _isRegistrationMode = false;

        public LoginWindow(IUserService userService, ISessionService sessionService)
        {
            InitializeComponent();
            _userService = userService;
            _sessionService = sessionService;

            UpdateUiState();
        }

        private void ToggleMode_Click(object sender, RoutedEventArgs e)
        {
            _isRegistrationMode = !_isRegistrationMode;
            UpdateUiState();
            ClearInputs();
            HideError();
        }

        private void UpdateUiState()
        {
            if (_isRegistrationMode)
            {
                TitleText.Text = "Создание аккаунта";
                ConfirmPasswordPanel.Visibility = Visibility.Visible;
                MainActionButton.Content = "Зарегистрироваться";
                ToggleTextLabel.Text = "Уже есть аккаунт?";
                ToggleModeButton.Content = "Войти";
                RememberMeCheck.Visibility = Visibility.Collapsed;
            }
            else
            {
                TitleText.Text = "Вход в систему";
                ConfirmPasswordPanel.Visibility = Visibility.Collapsed;
                MainActionButton.Content = "→ Войти";
                ToggleTextLabel.Text = "Нет аккаунта?";
                ToggleModeButton.Content = "Регистрация";
                RememberMeCheck.Visibility = Visibility.Visible;
            }
        }

        private async void MainAction_Click(object sender, RoutedEventArgs e)
        {
            HideError();

            string username = UsernameBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ShowError("Пожалуйста, заполните все обязательные поля.");
                return;
            }

            MainActionButton.IsEnabled = false;

            try
            {
                if (_isRegistrationMode)
                {
                    string confirmPassword = ConfirmPasswordBox.Password;

                    if (password != confirmPassword)
                    {
                        ShowError("Пароли не совпадают.");
                        MainActionButton.IsEnabled = true;
                        return;
                    }

                    if (password.Length < 4)
                    {
                        ShowError("Пароль слишком короткий (минимум 4 символа).");
                        MainActionButton.IsEnabled = true;
                        return;
                    }

                    bool success = await _userService.RegisterAsync(username, password);
                    if (success)
                    {
                        MessageBox.Show("Аккаунт создан! Теперь вы можете войти.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        _isRegistrationMode = false;
                        UpdateUiState();
                        PasswordBox.Clear();
                        ConfirmPasswordBox.Clear();
                    }
                    else
                    {
                        ShowError("Пользователь с таким логином уже существует.");
                    }
                }
                else
                {
                    var user = await _userService.AuthenticateAsync(username, password);
                    if (user != null)
                    {
                        _sessionService.CurrentUser = user;

                        if (RememberMeCheck.IsChecked == true)
                        {
                            string token = await _userService.GenerateRememberTokenAsync(user.Id);
                            SaveTokenLocally(token);
                        }

                        DialogResult = true;
                        Close();
                    }
                    else
                    {
                        ShowError("Неверный логин или пароль.");
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка: {ex.Message}");
            }
            finally
            {
                MainActionButton.IsEnabled = true;
            }
        }

        private void SaveTokenLocally(string token)
        {
            try
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string folder = Path.Combine(appData, "RNotes");

                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                string filePath = Path.Combine(folder, "session.dat");
                File.WriteAllText(filePath, token);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось сохранить данные для авто-входа: {ex.Message}", "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorPanel.Visibility = Visibility.Visible;
        }

        private void HideError()
        {
            ErrorPanel.Visibility = Visibility.Collapsed;
        }

        private void ClearInputs()
        {
            UsernameBox.Text = string.Empty;
            PasswordBox.Clear();
            ConfirmPasswordBox.Clear();
        }
    }
}