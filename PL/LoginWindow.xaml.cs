using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PL.Courier;

namespace PL
{
    /// <summary>
    /// Interaction logic for LoginWindow.xaml
    /// </summary>
    public partial class LoginWindow : Window
    {
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        // Basic binding properties (no MVVM framework needed)
        public string UserIdText { get; set; } = string.Empty;
        public string PasswordText { get; set; } = string.Empty;

        public static readonly DependencyProperty PasswordBoxVisibilityProperty =
            DependencyProperty.Register(
                nameof(PasswordBoxVisibility),
                typeof(Visibility),
                typeof(LoginWindow),
                new PropertyMetadata(Visibility.Visible));

        public Visibility PasswordBoxVisibility
        {
            get => (Visibility)GetValue(PasswordBoxVisibilityProperty);
            set => SetValue(PasswordBoxVisibilityProperty, value);
        }

        public static readonly DependencyProperty PasswordTextBoxVisibilityProperty =
            DependencyProperty.Register(
                nameof(PasswordTextBoxVisibility),
                typeof(Visibility),
                typeof(LoginWindow),
                new PropertyMetadata(Visibility.Collapsed));

        public Visibility PasswordTextBoxVisibility
        {
            get => (Visibility)GetValue(PasswordTextBoxVisibilityProperty);
            set => SetValue(PasswordTextBoxVisibilityProperty, value);
        }

        private bool _isPasswordVisible;

        public LoginWindow()
        {
            InitializeComponent();
        }

        private void UserId_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            // Only digits for ID
            e.Handled = !Regex.IsMatch(e.Text, "^[0-9]+$");
        }

        private void PwdBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            // Keep PasswordText in sync even while masked
            if (sender is PasswordBox pb)
            {
                PasswordText = pb.Password;

                // If password is currently visible, keep the TextBox synced too
                if (txtPassword != null && PasswordTextBoxVisibility == Visibility.Visible)
                {
                    txtPassword.Text = pb.Password;
                }
            }
        }

        private void BtnTogglePasswordVisibility_Click(object sender, RoutedEventArgs e)
        {
            _isPasswordVisible = !_isPasswordVisible;

            if (_isPasswordVisible)
            {
                PasswordBoxVisibility = Visibility.Collapsed;
                PasswordTextBoxVisibility = Visibility.Visible;
                eyeIcon.Text = "👁‍🗨";

                // sync visible textbox
                txtPassword.Text = pwdBox.Password;
                txtPassword.Focus();
                txtPassword.CaretIndex = txtPassword.Text.Length;
            }
            else
            {
                PasswordBoxVisibility = Visibility.Visible;
                PasswordTextBoxVisibility = Visibility.Collapsed;
                eyeIcon.Text = "👁";

                // sync back to passwordbox
                pwdBox.Password = txtPassword.Text;
                pwdBox.Focus();
            }
        }

        private void BtnConnect_Click(object sender, RoutedEventArgs e)
        {
            // Validate inputs
            if (!int.TryParse(UserIdText?.Trim(), out int userId))
            {
                MessageBox.Show("User ID must be a number.", "Login Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string password = _isPasswordVisible ? (txtPassword.Text ?? string.Empty) : (pwdBox.Password ?? string.Empty);
            if (string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Password cannot be empty.", "Login Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // BL decides whether it's Manager or Courier (or throws)
                string userType = s_bl.Courier.TryToEnterTheSystem(userId, password);

                if (string.Equals(userType, "Manager", StringComparison.OrdinalIgnoreCase))
                {
                    // Manager -> Main window with requesterId = manager id
                    var main = new MainWindow(userId);
                    main.Show();
                    Close();
                    return;
                }

                if (string.Equals(userType, "Courier", StringComparison.OrdinalIgnoreCase))
                {
                    // Courier -> courier manager window (your app already supports courier-mode via CourierWindow)
                    var courierWindow = new CourierWindow(id: userId, requesterId: userId, isCourierMode: true);
                    courierWindow.Show();
                    Close();
                    return;
                }

                MessageBox.Show("Unknown user type returned from the system.", "Login Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Login failed:\n\n{ex.Message}", "Login Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
