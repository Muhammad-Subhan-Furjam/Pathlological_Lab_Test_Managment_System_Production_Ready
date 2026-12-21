using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PathoLabProCSharp.Services;

namespace PathoLabProCSharp.Views
{
    public partial class LoginWindow : Window
    {
        private readonly AuthService _authService = new();
        private bool _isLoggedIn = false;

        public LoginWindow()
        {
            InitializeComponent();
        }

        private bool _isPasswordRevealed = false;

        private void BtnTogglePassword_Click(object sender, RoutedEventArgs e)
        {
            _isPasswordRevealed = !_isPasswordRevealed;
            if (_isPasswordRevealed)
            {
                TxtPasswordVisible.Text = TxtPassword.Password;
                TxtPasswordVisible.Visibility = Visibility.Visible;
                TxtPassword.Visibility = Visibility.Collapsed;
                IconPasswordToggle.Data = (Geometry)FindResource("IconEyeSlash");
                IconPasswordToggle.Fill = (Brush)FindResource("AccentBlue");
                BtnTogglePassword.ToolTip = "Hide Password";
                TxtPasswordVisible.Focus();
                TxtPasswordVisible.CaretIndex = TxtPasswordVisible.Text.Length;
            }
            else
            {
                TxtPassword.Password = TxtPasswordVisible.Text;
                TxtPassword.Visibility = Visibility.Visible;
                TxtPasswordVisible.Visibility = Visibility.Collapsed;
                IconPasswordToggle.Data = (Geometry)FindResource("IconEyeNormal");
                IconPasswordToggle.Fill = (Brush)FindResource("TextMuted");
                BtnTogglePassword.ToolTip = "Show Password";
                TxtPassword.Focus();
            }
        }

        private void TxtPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (!_isPasswordRevealed && TxtPasswordVisible != null)
            {
                TxtPasswordVisible.Text = TxtPassword.Password;
            }
        }

        private void TxtPasswordVisible_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isPasswordRevealed && TxtPassword != null)
            {
                TxtPassword.Password = TxtPasswordVisible.Text;
            }
        }

        private void CmbPreset_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TxtUsername == null || TxtPassword == null) return;

            string pass = CmbPreset.SelectedIndex == 0 ? "admin123" : "employee123";
            string user = CmbPreset.SelectedIndex == 0 ? "admin" : "employee";

            TxtUsername.Text = user;
            TxtPassword.Password = pass;
            if (TxtPasswordVisible != null)
            {
                TxtPasswordVisible.Text = pass;
            }
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string username = TxtUsername.Text.Trim();
            string password = (_isPasswordRevealed ? TxtPasswordVisible.Text : TxtPassword.Password).Trim();

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Please enter both username and password.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var (success, message) = _authService.Login(username, password);
            if (success)
            {
                _isLoggedIn = true;
                var mainWin = new MainWindow();
                Application.Current.MainWindow = mainWin;
                mainWin.Show();
                Close();
            }
            else
            {
                MessageBox.Show(message, "Login Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            if (!_isLoggedIn && (Application.Current.MainWindow == null || Application.Current.MainWindow == this))
            {
                Application.Current.Shutdown();
            }
        }
    }
}
