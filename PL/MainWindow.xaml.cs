using System;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using PL.Courier;
using PL.Order;

namespace PL
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();
        private int _managerId;
        
        public DateTime CurrentSystemTime
        {
            get { return (DateTime)GetValue(CurrentSystemTimeProperty); }
            set { SetValue(CurrentSystemTimeProperty, value); }
        }

        public static readonly DependencyProperty CurrentSystemTimeProperty =
            DependencyProperty.Register("CurrentSystemTime", typeof(DateTime), typeof(MainWindow), new PropertyMetadata(DateTime.Now));

        public BO.Config Configuration
        {
            get { return (BO.Config)GetValue(ConfigurationProperty); }
            set { SetValue(ConfigurationProperty, value); }
        }

        public static readonly DependencyProperty ConfigurationProperty =
            DependencyProperty.Register("Configuration", typeof(BO.Config), typeof(MainWindow));

        // Default parameterless constructor (existing behavior)
        public MainWindow()
        {
            InitializeComponent();
        }

        // NEW: constructor overload that accepts a requester/manager id.
        // If an id is provided it will be kept; Window_Loaded only falls back to config when _managerId == 0.
        public MainWindow(int requesterId)
        {
            _managerId = requesterId;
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

            // Only override _managerId from configuration when no id was supplied to the constructor.
            if (_managerId == 0)
            {
                _managerId = Configuration.ManagerId;
            }
            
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
            // Update UI on the correct thread (required for background thread updates)
            Dispatcher.Invoke(() => CurrentSystemTime = s_bl.Admin.GetClock());
        }

        /// <summary>
        /// Observer method invoked by BL.ObserverManager whenever configuration variables are updated
        /// </summary>
        private void ConfigObserver()
        {
            // Update UI on the correct thread
            Dispatcher.Invoke(() => 
            {
                Configuration = s_bl.Admin.GetConfig();

                // Only update _managerId from configuration if no explicit requester id was provided
                if (_managerId == 0)
                {
                    _managerId = Configuration.ManagerId;
                }
            });
        }

        /// <summary>
        /// Event handler for the "Handle Couriers" button.
        /// Opens the courier list window with manager ID as requester.
        /// </summary>
        private void BtnOpenListDisplay_Click(object sender, RoutedEventArgs e)
        {
            new CourierListWindow(_managerId).Show();
        }

        /// <summary>
        /// Event handler for the "Handle Orders" button.
        /// Opens the order list window with manager ID as requester.
        /// </summary>
        private void BtnHandleOrders_Click(object sender, RoutedEventArgs e)
        {
            new OrderListWindow(_managerId).Show();
        }

        private void BtnAdvanceMinute_Click(object sender, RoutedEventArgs e)
        {
            s_bl.Admin.ForwardClock(BO.TimeUnit.MINUTE);
        }

        private void BtnAdvanceHour_Click(object sender, RoutedEventArgs e)
        {
            s_bl.Admin.ForwardClock(BO.TimeUnit.HOUR);
        }

        private void BtnAdvanceDay_Click(object sender, RoutedEventArgs e)
        {
            s_bl.Admin.ForwardClock(BO.TimeUnit.DAY);
        }

        private void BtnAdvanceYear_Click(object sender, RoutedEventArgs e)
        {
            s_bl.Admin.ForwardClock(BO.TimeUnit.YEAR);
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
    }
}