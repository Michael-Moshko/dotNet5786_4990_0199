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
using PL.Helpers; //stage7
using PL.Order;

namespace PL
{
    /// <summary>
    /// Manager main window (configuration + clock/simulator controls).
    ///
    /// This code-behind is intentionally "light MVVM":
    /// - Uses DependencyProperties for binding instead of INotifyPropertyChanged.
    /// - Uses BL observers (Stage5) to refresh the UI when clock/config/orders change.
    /// - Uses `ObserverMutex` (Stage7) to throttle repeated observer callbacks.
    ///
    /// UI flow:
    /// - Opened by `LoginWindow` when a manager logs in.
    /// - Can open sub-windows (couriers list, orders list) while staying on screen.
    /// </summary>
    public partial class MainWindow : Window
    {
        // Single BL instance for the UI process.
        // Factory resolves concrete BL implementation.
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        // The manager ID to send as requesterId for privileged operations.
        // Initialized from login window (preferred) or from config (fallback).
        private int _managerId;

        // Keep only one instance of each manager sub-window open (UX + avoids duplicated observers).
        private CourierListWindow? _courierListWindow;
        private OrderListWindow? _orderListWindow;

        // ----------------- Bindable state (DependencyProperties) -----------------

        /// <summary>
        /// Current application clock (DAL clock). Updated via BL clock observers.
        /// </summary>
        public DateTime CurrentSystemTime
        {
            get { return (DateTime)GetValue(CurrentSystemTimeProperty); }
            set { SetValue(CurrentSystemTimeProperty, value); }
        }

        public static readonly DependencyProperty CurrentSystemTimeProperty =
            DependencyProperty.Register(
                "CurrentSystemTime",
                typeof(DateTime),
                typeof(MainWindow),
                new PropertyMetadata(DateTime.Now));

        /// <summary>
        /// Editable configuration snapshot.
        /// Bound to the right-side config editor form.
        /// </summary>
        public BO.Config Configuration
        {
            get { return (BO.Config)GetValue(ConfigurationProperty); }
            set
            {
                SetValue(ConfigurationProperty, value);

                // `BO.Config` does not necessarily implement INotifyPropertyChanged.
                // With DataContext=self and nested bindings (Configuration.*), WPF updates reliably
                // when the Configuration reference is replaced. This call ensures bindings refresh
                // even if the same instance is reused by BL.
                BindingOperations.GetBindingExpressionBase(this, ConfigurationProperty)?.UpdateTarget();
            }
        }

        public static readonly DependencyProperty ConfigurationProperty =
            DependencyProperty.Register("Configuration", typeof(BO.Config), typeof(MainWindow));

        /// <summary>
        /// Simulator interval in minutes.
        /// BL simulator ticks once per second and advances clock by this many minutes per tick.
        /// </summary>
        public int Interval
        {
            get => (int)GetValue(IntervalProperty);
            set => SetValue(IntervalProperty, value);
        }

        public static readonly DependencyProperty IntervalProperty =
            DependencyProperty.Register(nameof(Interval), typeof(int), typeof(MainWindow), new PropertyMetadata(1));

        /// <summary>
        /// Bound to UI so buttons/labels can reflect simulator state.
        /// </summary>
        public bool IsSimulatorRunning
        {
            get => (bool)GetValue(IsSimulatorRunningProperty);
            set => SetValue(IsSimulatorRunningProperty, value);
        }

        public static readonly DependencyProperty IsSimulatorRunningProperty =
            DependencyProperty.Register(nameof(IsSimulatorRunning), typeof(bool), typeof(MainWindow), new PropertyMetadata(false));

        /// <summary>
        /// Order summary is a fixed-size matrix flattened into an array:
        ///5 (OrderStatus) *3 (ScheduleStatus) =15.
        ///
        /// The XAML binds each tile to a specific index (e.g., `[0]`, `[1]`...).
        /// </summary>
        public int[] OrderSummaryData
        {
            get => (int[])GetValue(OrderSummaryDataProperty);
            set => SetValue(OrderSummaryDataProperty, value);
        }

        public static readonly DependencyProperty OrderSummaryDataProperty =
            DependencyProperty.Register(nameof(OrderSummaryData), typeof(int[]), typeof(MainWindow), new PropertyMetadata(new int[15]));

        // ----------------- Construction / lifetime -----------------

        /// <summary>
        /// Default constructor (designer/support).
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Preferred constructor - provided by login window.
        /// </summary>
        public MainWindow(int requesterId)
        {
            _managerId = requesterId;
            InitializeComponent();
        }

        /// <summary>
        /// WPF Loaded event:
        /// - reads initial state from BL
        /// - registers observers
        /// - populates summary
        /// </summary>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // UI reads clock/config from BL (which wraps DAL Config).
            CurrentSystemTime = s_bl.Admin.GetClock();
            Configuration = s_bl.Admin.GetConfig();

            // Ensure current UI shows the latest config values.
            BindingOperations.GetBindingExpressionBase(this, ConfigurationProperty)?.UpdateTarget();

            // If the login window passed a manager id, keep it.
            // Otherwise fall back to the configured ManagerId.
            if (_managerId == 0)
            {
                _managerId = Configuration.ManagerId;
            }

            // Observers (Stage5): BL pushes notifications, UI refreshes without polling.
            s_bl.Admin.AddClockObserver(ClockObserver);
            s_bl.Admin.AddConfigObserver(ConfigObserver);
            s_bl.Order.AddObserver(OrderSummaryObserver);

            LoadOrderSummary();

            // Defensive: interval should never be <=0.
            if (Interval <= 0)
                Interval = 1;
        }

        /// <summary>
        /// WPF Closed event:
        /// - stops simulator if still running
        /// - unregisters observers to prevent memory leaks
        /// </summary>
        private void Window_Closed(object sender, EventArgs e)
        {
            // Stop simulator if still running.
            // Wrapped in try/catch so close never crashes the UI.
            if (IsSimulatorRunning)
            {
                try { s_bl.Admin.StopSimulator(); }
                catch { /* ignore on close */ }
                IsSimulatorRunning = false;
            }

            // Remove observers to prevent memory leaks (window may be reopened).
            s_bl.Admin.RemoveClockObserver(ClockObserver);
            s_bl.Admin.RemoveConfigObserver(ConfigObserver);
            s_bl.Order.RemoveObserver(OrderSummaryObserver);
        }

        // ObserverMutex throttles repeated observer callbacks so UI doesn't overload itself.
        private readonly ObserverMutex _clockMutex = new(); //stage7
        private void ClockObserver()
        {
            #region Stage7 (for multithreading)
            if (_clockMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            _ = Dispatcher.BeginInvoke(async () =>
            {
                // BL observers may fire on background threads; Dispatcher marshals back to UI thread.
                CurrentSystemTime = s_bl.Admin.GetClock();

                if (await _clockMutex.UnsetLoadInProgressAndCheckRestartRequested())
                    ClockObserver();
            });
            #endregion Stage7
        }

        private readonly ObserverMutex _configMutex = new(); //stage7
        private void ConfigObserver()
        {
            #region Stage7
            if (_configMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            _ = Dispatcher.BeginInvoke(async () =>
            {
                Configuration = s_bl.Admin.GetConfig();

                // Force refresh of nested Configuration.* bindings.
                BindingOperations.GetBindingExpressionBase(this, ConfigurationProperty)?.UpdateTarget();

                // Only update manager id from config if no explicit requester id was provided.
                if (_managerId == 0)
                {
                    _managerId = Configuration.ManagerId;
                }

                if (await _configMutex.UnsetLoadInProgressAndCheckRestartRequested())
                    ConfigObserver();
            });
            #endregion Stage7
        }

        private readonly ObserverMutex _orderSummaryMutex = new(); //stage7
        private void OrderSummaryObserver()
        {
            #region Stage7
            if (_orderSummaryMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            _ = Dispatcher.BeginInvoke(async () =>
            {
                LoadOrderSummary();

                if (await _orderSummaryMutex.UnsetLoadInProgressAndCheckRestartRequested())
                    OrderSummaryObserver();
            });
            #endregion Stage7
        }

        private void LoadOrderSummary()
        {
            try
            {
                // Summary is computed in BL from DAL data.
                OrderSummaryData = s_bl.Order.GetOrderSummary(_managerId);
            }
            catch
            {
                // Keep UI stable even if summary calculation fails.
                OrderSummaryData = new int[15];
            }
        }

        /// <summary>
        /// Event handler for the "Handle Couriers" button.
        /// Opens the courier list window with manager ID as requester.
        /// Ensures only one such window is open at a time.
        /// </summary>
        private void BtnOpenListDisplay_Click(object sender, RoutedEventArgs e)
        {
            // Ensure only one Couriers window is open.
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
            // Ensure only one Orders window is open.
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
            // UX helper: restore minimized window and bring it to foreground.
            if (window.WindowState == WindowState.Minimized)
                window.WindowState = WindowState.Normal;

            window.Activate();
            window.Topmost = true;
            window.Topmost = false;
            window.Focus();
        }

        private void BtnAdvanceMinute_Click(object sender, RoutedEventArgs e)
        {
            // Advance the system clock (DAL clock) by one minute.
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
            // UI-level guard: prevent updating when required fields are missing.
            // This does not change the persistence logic; it only provides a friendlier message.
            var missing = global::Helpers.Tools.GetMissingConfigFields(Configuration).ToList();
            if (missing.Count > 0)
            {
                UiMessages.Warning(
                    "Missing or invalid configuration values:\n\n- " + string.Join("\n- ", missing) +
                    "\n\nPlease fill all required fields and try again.",
                    "Invalid configuration");
                return;
            }

            // Persist config edits to BL/DAL.
            try
            {
                s_bl.Admin.SetConfig(Configuration);
                UiMessages.Info("Configuration updated successfully.", "Configuration");
            }
            catch (BO.BlInvalidValueException ex)
            {
                // Validation problems (missing/invalid values)
                UiMessages.Warning(ex.Message, "Invalid configuration");
            }
            catch (BO.BlNullPropertyException ex)
            {
                // Missing required properties
                UiMessages.Warning(ex.Message, "Invalid configuration");
            }
            catch (Exception ex)
            {
                // Any other failure (DAL/IO/etc.)
                UiMessages.Error(ex, "Configuration update failed. Please try again.", "Configuration");
            }
        }

        /// <summary>
        /// Event handler for the "Initialize Database" button.
        /// Prompts the user for confirmation, then initializes the database with sample data.
        /// </summary>
        private void BtnInitializeDatabase_Click(object sender, RoutedEventArgs e)
        {
            // User Confirmation
            var confirm = UiMessages.Confirm(
                "This will create sample data for the system.\n\nDo you want to continue?",
                "Initialize database");

            if (!confirm)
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
            var confirm = UiMessages.Confirm(
                "This will delete all current data.\n\nDo you want to continue?",
                "Reset database");

            if (!confirm)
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
                // Reset clock to DateTime.Now (in DAL) and notify observers.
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
                    // Start simulator: advances clock in the background.
                    s_bl.Admin.StartSimulator(Interval);
                    IsSimulatorRunning = true;
                }
                else
                {
                    // Stop simulator.
                    s_bl.Admin.StopSimulator();
                    IsSimulatorRunning = false;
                }
            }
            catch (BO.BlInvalidPerformanceWhileSimulatorRunningException ex)
            {
                // BL rejects certain operations while simulator is running.
                UiMessages.Warning(ex.Message, "Simulator");
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex, "We couldn't change simulator state.", "Simulator");
            }
        }

        private void BtnOrderSummary_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn)
                return;

            if (btn.Tag is not string tag)
                return;

            var parts = tag.Split(',');
            if (parts.Length != 2)
                return;

            if (!int.TryParse(parts[0], out int orderStatusIndex) ||
                !int.TryParse(parts[1], out int scheduleStatusIndex))
                return;

            var orderStatus = (BO.OrderStatus)orderStatusIndex;
            var scheduleStatus = (BO.ScheduleStatus)scheduleStatusIndex;

            // Open orders handler and apply filter
            if (_orderListWindow is null)
            {
                _orderListWindow = new OrderListWindow(_managerId);
                _orderListWindow.Closed += (_, _) => _orderListWindow = null;
                _orderListWindow.Show();
            }
            else
            {
                BringToFront(_orderListWindow);
            }

            // Apply filter (no new window required)
            _orderListWindow.ApplySummaryFilters(orderStatus, scheduleStatus);
        }
    }
}
