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
using PL.Helpers; //stage7

namespace PL
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();
        private int _managerId;

        // Only one instance of each manager sub-window at a time
        private CourierListWindow? _courierListWindow;
        private OrderListWindow? _orderListWindow;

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

        public int Interval
        {
            get => (int)GetValue(IntervalProperty);
            set => SetValue(IntervalProperty, value);
        }

        public static readonly DependencyProperty IntervalProperty =
            DependencyProperty.Register(nameof(Interval), typeof(int), typeof(MainWindow), new PropertyMetadata(1));

        public bool IsSimulatorRunning
        {
            get => (bool)GetValue(IsSimulatorRunningProperty);
            set => SetValue(IsSimulatorRunningProperty, value);
        }

        public static readonly DependencyProperty IsSimulatorRunningProperty =
            DependencyProperty.Register(nameof(IsSimulatorRunning), typeof(bool), typeof(MainWindow), new PropertyMetadata(false));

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

            // sensible default for interval textbox
            if (Interval <=0)
                Interval =1;
        }

        /// <summary>
        /// Event handler for the Window Closed event.
        /// Unregisters observers to prevent memory leaks and ensure proper cleanup.
        /// </summary>
        private void Window_Closed(object sender, EventArgs e)
        {
            // Stop simulator if still running (as if Stop was pressed)
            if (IsSimulatorRunning)
            {
                try { s_bl.Admin.StopSimulator(); }
                catch { /* ignore on close */ }
                IsSimulatorRunning = false;
            }

            // Remove Clock Observer
            s_bl.Admin.RemoveClockObserver(ClockObserver);
            
            // Remove Configuration Observer
            s_bl.Admin.RemoveConfigObserver(ConfigObserver);
        }

        /// <summary>
        /// Observer method invoked by BL.ObserverManager whenever the system clock value is updated
        /// </summary>
        private readonly ObserverMutex _clockMutex = new(); //stage7
        private void ClockObserver()
        {
            #region Stage7 (for multithreading)
            if (_clockMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            _ = Dispatcher.BeginInvoke(async () =>
            {
                // Update UI on the correct thread (required for background thread updates)
                CurrentSystemTime = s_bl.Admin.GetClock();

                if (await _clockMutex.UnsetLoadInProgressAndCheckRestartRequested())
                    ClockObserver();
            });
            #endregion Stage7 (for multithreading)
        }

        /// <summary>
        /// Observer method invoked by BL.ObserverManager whenever configuration variables are updated
        /// </summary>
        private readonly ObserverMutex _configMutex = new(); //stage7
        private void ConfigObserver()
        {
            #region Stage7 (for multithreading)
            if (_configMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            _ = Dispatcher.BeginInvoke(async () =>
            {
                // Update UI on the correct thread
                Configuration = s_bl.Admin.GetConfig();

                // Only update _managerId from configuration if no explicit requester id was provided
                if (_managerId == 0)
                {
                    _managerId = Configuration.ManagerId;
                }

                if (await _configMutex.UnsetLoadInProgressAndCheckRestartRequested())
                    ConfigObserver();
            });
            #endregion Stage7 (for multithreading)
        }

        /// <summary>
        /// Event handler for the "Handle Couriers" button.
        /// Opens the courier list window with manager ID as requester.
        /// Ensures only one such window is open at a time.
        /// </summary>
        private void BtnOpenListDisplay_Click(object sender, RoutedEventArgs e)
        {
            if (_courierListWindow is not null)
            {
                UiMessages.Info(
                    "The Couriers window is already open.\n\nWe will bring it to the front.",
                    "Window already open");

                BringToFront(_courierListWindow);
                return;
            }

            _courierListWindow = new CourierListWindow(_managerId);
            _courierListWindow.Closed += (_, _) => _courierListWindow = null;
            _courierListWindow.Show();
        }

        /// <summary>
        /// Event handler for the "Handle Orders" button.
        /// Opens the order list window with manager ID as requester.
        /// Ensures only one such window is open at a time.
        /// </summary>
        private void BtnHandleOrders_Click(object sender, RoutedEventArgs e)
        {
            if (_orderListWindow is not null)
            {
                UiMessages.Info(
                    "The Orders window is already open.\n\nWe will bring it to the front.",
                    "Window already open");

                BringToFront(_orderListWindow);
                return;
            }

            _orderListWindow = new OrderListWindow(_managerId);
            _orderListWindow.Closed += (_, _) => _orderListWindow = null;
            _orderListWindow.Show();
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
                "This will create sample data for the system.\n\nDo you want to continue?",
                "Initialize database",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                Mouse.OverrideCursor = Cursors.Wait;
                s_bl.Admin.InitializeDB();

                UiMessages.Info("The database was initialized successfully.", "Initialized");
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                    "We couldn't initialize the database. Please try again.",
                    "Initialization failed");
            }
            finally
            {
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
                "This will delete all current data.\n\nDo you want to continue?",
                "Reset database",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                Mouse.OverrideCursor = Cursors.Wait;
                s_bl.Admin.ResetDB();

                UiMessages.Info("The database was reset successfully.", "Reset complete");
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                    "We couldn't reset the database. Please try again.",
                    "Reset failed");
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }
        }

        private void BtnResetClock_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                s_bl.Admin.ResetClock();
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex, "We couldn't reset the clock.", "Reset clock failed");
            }
        }

        private void BtnToggleSimulator_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!IsSimulatorRunning)
                {
                    // Start
                    s_bl.Admin.StartSimulator(Interval);
                    IsSimulatorRunning = true;
                }
                else
                {
                    // Stop
                    s_bl.Admin.StopSimulator();
                    IsSimulatorRunning = false;
                }
            }
            catch (BO.BlInvalidPerformanceWhileSimulatorRunningException ex)
            {
                UiMessages.Warning(ex.Message, "Simulator");
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex, "We couldn't change simulator state.", "Simulator");
            }
        }
    }
}