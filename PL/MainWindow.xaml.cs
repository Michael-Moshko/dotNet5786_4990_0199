using PL.Courier;
using System;
using System.Data;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Linq; // Add this at the top with other using statements

namespace PL
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();
        
        public DateTime CurrentSystemTime
        {
            get { return (DateTime)GetValue(CurrentTimeProperty); }
            set { SetValue(CurrentTimeProperty, value); }
        }

        public static readonly DependencyProperty CurrentTimeProperty =
            DependencyProperty.Register("CurrentTime", typeof(DateTime), typeof(MainWindow));

        public BO.Config Configuration
        {
            get { return (BO.Config)GetValue(ConfigurationProperty); }
            set { SetValue(ConfigurationProperty, value); }
        }

        public static readonly DependencyProperty ConfigurationProperty =
            DependencyProperty.Register("Configuration", typeof(BO.Config), typeof(MainWindow));

        public MainWindow()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Event handler for the Window Loaded event.
        /// Initializes the system clock and configuration, and registers observers.
        /// </summary>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Initialize Clock
            CurrentSystemTime = s_bl.Admin.GetClock();
            
            // Initialize Configuration
            Configuration = s_bl.Admin.GetConfig();
            
            // Register Clock Observer
            s_bl.Admin.AddClockObserver(ClockObserver);
            
            // Register Configuration Observer
            s_bl.Admin.AddConfigObserver(ConfigObserver);
        }

        /// <summary>
        /// Event handler for the Window Closed event.
        /// Unregisters observers to prevent memory leaks and ensure proper cleanup.
        /// </summary>
        private void Window_Closed(object sender, EventArgs e)
        {
            // Remove Clock Observer
            s_bl.Admin.RemoveClockObserver(ClockObserver);
            
            // Remove Configuration Observer
            s_bl.Admin.RemoveConfigObserver(ConfigObserver);
        }

        /// <summary>
        /// Observer method invoked by BL.ObserverManager whenever the system clock value is updated
        /// </summary>
        private void ClockObserver()
        {
            CurrentSystemTime = s_bl.Admin.GetClock();
        }

        /// <summary>
        /// Observer method invoked by BL.ObserverManager whenever configuration variables are updated
        /// </summary>
        private void ConfigObserver()
        {
            Configuration = s_bl.Admin.GetConfig();
        }

        /// <summary>
        /// Event handler for the "Open List Display" button.
        /// Opens the list view window to display and manage orders/deliveries.
        /// Uses Show() to allow non-blocking access to both windows.
        /// </summary>
        private void BtnOpenListDisplay_Click(object sender, RoutedEventArgs e)
        {
            new CourierWindow().Show();
        }

        private void BtnAdvanceMinute_Click(object sender, RoutedEventArgs e)
        {
            s_bl.Admin.ForwardClock(BO.TimeUnit.MINUTE);
            CurrentSystemTime = s_bl.Admin.GetClock();
        }

        private void BtnAdvanceHour_Click(object sender, RoutedEventArgs e)
        {
            s_bl.Admin.ForwardClock(BO.TimeUnit.HOUR);
            CurrentSystemTime = s_bl.Admin.GetClock();
        }

        private void BtnAdvanceDay_Click(object sender, RoutedEventArgs e)
        {
            s_bl.Admin.ForwardClock(BO.TimeUnit.DAY);
            CurrentSystemTime = s_bl.Admin.GetClock();
        }

        private void BtnAdvanceYear_Click(object sender, RoutedEventArgs e)
        {
            s_bl.Admin.ForwardClock(BO.TimeUnit.YEAR);
            CurrentSystemTime = s_bl.Admin.GetClock();
        }

        private void BtnUpdateConfiguration_Click(object sender, RoutedEventArgs e)
        {
            s_bl.Admin.SetConfig(Configuration);
        }

        /// <summary>
        /// Event handler for the "Initialize Database" button.
        /// Prompts the user for confirmation, then initializes the database with sample data.
        /// </summary>
        private void BtnInitializeDatabase_Click(object sender, RoutedEventArgs e)
        {
            // User Confirmation
            MessageBoxResult result = MessageBox.Show(
                "Are you sure you want to initialize the database? This will populate it with sample data.",
                "Confirm Database Initialization",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                // Change cursor to Wait
                Mouse.OverrideCursor = Cursors.Wait;

                // Note: Optionally close all windows except Main Window before initializing
                // CloseAllWindowsExceptMain();

                // Call BL method to initialize database
                s_bl.Admin.InitializeDB();

                MessageBox.Show(
                    "Database initialized successfully!",
                    "Success",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error initializing database: {ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                // Restore cursor to normal
                Mouse.OverrideCursor = null;
            }
        }

        /// <summary>
        /// Event handler for the "Reset Database" button.
        /// Prompts the user for confirmation, then resets the database to its initial state.
        /// </summary>
        private void BtnResetDatabase_Click(object sender, RoutedEventArgs e)
        {
            // User Confirmation
            MessageBoxResult result = MessageBox.Show(
                "Are you sure you want to reset the database? This will delete all data and cannot be undone!",
                "Confirm Database Reset",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                // Change cursor to Wait
                Mouse.OverrideCursor = Cursors.Wait;

                // Note: Optionally close all windows except Main Window before resetting
                // CloseAllWindowsExceptMain();

                // Call BL method to reset database
                s_bl.Admin.ResetDB();

                MessageBox.Show(
                    "Database reset successfully!",
                    "Success",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error resetting database: {ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                // Restore cursor to normal
                Mouse.OverrideCursor = null;
            }
        }

        // Note: Helper method to close all open windows except the Main Window (currently disabled)
        // This can be uncommented and called before database operations if needed
        /*
        /// <summary>
        /// Helper method to close all open windows except the Main Window.
        /// </summary>
        private void CloseAllWindowsExceptMain()
        {
            // Create a list of windows to close (to avoid collection modification during iteration)
            var windowsToClose = Application.Current.Windows
                .OfType<Window>()
                .Where(w => w != this)
                .ToList();

            // Close each window
            foreach (var window in windowsToClose)
            {
                window.Close();
            }
        }
        */
    }
}