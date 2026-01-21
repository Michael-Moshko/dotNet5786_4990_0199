using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PL.Courier;

namespace PL
{
    /// <summary>
    /// Login window (always available).
    ///
    /// Responsibilities:
    /// - Collect UserId + Password
    /// - Delegate authentication to BL (`Courier.TryToEnterTheSystem`)
    /// - Route to the correct UI based on returned user type:
    /// - "Manager" -> open one `MainWindow` (single instance)
    /// - "Courier" -> open a `CourierWindow` (multiple allowed)
    ///
    /// Implementation notes:
    /// - This window uses a simple code-behind binding approach (no MVVM framework).
    /// - Password visibility toggle swaps between a `PasswordBox` (masked) and a `TextBox` (plain text).
    /// </summary>
    public partial class LoginWindow : Window
    {
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        // ----------------- Bindable state (DependencyProperties) -----------------

        /// <summary>
        /// Bound to the UserId TextBox.
        /// Implemented as a DependencyProperty so TwoWay binding works reliably with DataContext=self.
        /// </summary>
        public string UserIdText
        {
            get => (string)GetValue(UserIdTextProperty);
            set => SetValue(UserIdTextProperty, value);
        }

        public static readonly DependencyProperty UserIdTextProperty =
            DependencyProperty.Register(nameof(UserIdText), typeof(string), typeof(LoginWindow), new PropertyMetadata(string.Empty));

        /// <summary>
        /// Bound to the visible password TextBox.
        /// When masked mode is active, `PwdBox_PasswordChanged` keeps this in sync.
        /// </summary>
        public string PasswordText
        {
            get => (string)GetValue(PasswordTextProperty);
            set => SetValue(PasswordTextProperty, value);
        }

        public static readonly DependencyProperty PasswordTextProperty =
            DependencyProperty.Register(nameof(PasswordText), typeof(string), typeof(LoginWindow), new PropertyMetadata(string.Empty));

        // ----------------- Password visibility state -----------------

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

        // Current mode of the password viewport.
        private bool _isPasswordVisible;

        // Requirement: at most one manager window open at a time.
        private MainWindow? _adminMainWindow;

        public LoginWindow()
        {
            InitializeComponent();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            // Global Enter handler for the entire window
            if (e.Key == Key.Enter)
            {
                BtnConnect_Click(sender, e);
                e.Handled = true;
            }
        }

        private void Input_KeyDown(object sender, KeyEventArgs e)
        {
            // Enter key in input fields triggers login
            if (e.Key == Key.Enter)
            {
                BtnConnect_Click(sender, e);
                e.Handled = true;
            }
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
                UiMessages.Warning("Please enter a valid numeric User ID.", "Sign in");
                return;
            }

            string password = _isPasswordVisible ? (txtPassword.Text ?? string.Empty) : (pwdBox.Password ?? string.Empty);
            if (string.IsNullOrWhiteSpace(password))
            {
                UiMessages.Warning("Please enter your password.", "Sign in");
                return;
            }

            try
            {
                // BL decides whether it's Manager or Courier (or throws)
                string userType = s_bl.Courier.TryToEnterTheSystem(userId, password);

                // Success => clear fields for next login attempt
                ClearLoginFields();

                if (string.Equals(userType, "Manager", StringComparison.OrdinalIgnoreCase))
                {
                    // Requirement: only one manager can be connected
                    if (_adminMainWindow is not null)
                    {
                        UiMessages.Info(
                            "A manager session is already open.\n\nWe will bring it to the front.",
                            "Manager already open");

                        BringToFront(_adminMainWindow);
                        Activate();
                        return;
                    }

                    _adminMainWindow = new MainWindow(userId);
                    _adminMainWindow.Closed += (_, _) => _adminMainWindow = null;
                    _adminMainWindow.Show();

                    // Requirement: login window must always stay open/accessible
                    Activate();
                    return;
                }

                if (string.Equals(userType, "Courier", StringComparison.OrdinalIgnoreCase))
                {
                    // Requirement: unlimited couriers can be connected
                    var courierWindow = new CourierWindow(id: userId, requesterId: userId, isCourierMode: true);
                    courierWindow.Show();

                    // Requirement: login window must always stay open/accessible
                    Activate();
                    return;
                }

                UiMessages.Error(
                    "We couldn't sign you in because your account type is not recognized.\n\nPlease try again or contact support.",
                    "Sign in");
            }
            catch (Exception ex)
            {
                // Typical cases: wrong password / user not found. Show a clear message.
                UiMessages.Error(ex,
                    "Sign in failed. Please check your User ID and password and try again.",
                    "Sign in failed");
            }
        }

        private void ClearLoginFields()
        {
            UserIdText = string.Empty;
            PasswordText = string.Empty;

            // clear UI controls
            if (txtUserId != null) txtUserId.Text = string.Empty;
            if (pwdBox != null) pwdBox.Password = string.Empty;
            if (txtPassword != null) txtPassword.Text = string.Empty;

            // always go back to masked mode
            _isPasswordVisible = false;
            PasswordBoxVisibility = Visibility.Visible;
            PasswordTextBoxVisibility = Visibility.Collapsed;
            if (eyeIcon != null) eyeIcon.Text = "👁";

            // focus ID field for convenience
            txtUserId?.Focus();
        }

        private static void BringToFront(Window window)
        {
            if (window.WindowState == WindowState.Minimized)
                window.WindowState = WindowState.Normal;

            window.Activate();
            window.Topmost = true;
            window.Topmost = false;
            window.Focus();
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
