using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using PL.Helpers; //stage7

namespace PL.Order
{
    /// <summary>
    /// Order details window (Add / Update).
    ///
    /// Modes:
    /// - Add mode (`orderId==0`): user enters order fields; BL performs validation + geocoding on save.
    /// - Update mode (`orderId>0`): loads order details from BL; shows additional read-only status/history fields;
    /// registers an item observer so the UI refreshes if the order is changed elsewhere.
    ///
    /// Map:
    /// - Uses WebView2 to render a small Leaflet map (HTML generated in BL helper `Helpers.Tools.GenerateMapHtml`).
    /// - WebView2 runtime may be missing; in that case the window remains functional without the map.
    ///
    /// Concurrency:
    /// - BL observers may fire from background threads.
    /// - Uses Dispatcher + `ObserverMutex` (Stage7) to avoid overlapping refreshes.
    /// </summary>
    public partial class OrderWindow : Window
    {
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        private int _orderId;
        private int _requesterId;

        // WebView2 is optional (runtime might be missing). This flag prevents calling into it when unavailable.
        private bool _isWebViewInitialized;

        // Dependency Property for ButtonText
        public static readonly DependencyProperty ButtonTextProperty =
      DependencyProperty.Register(
        nameof(ButtonText),
        typeof(string),
        typeof(OrderWindow),
        new PropertyMetadata(string.Empty));

        public string ButtonText
        {
            get { return (string)GetValue(ButtonTextProperty); }
            set { SetValue(ButtonTextProperty, value); }
        }

        // Dependency Property for CurrentOrder
        public static readonly DependencyProperty CurrentOrderProperty =
      DependencyProperty.Register(
        nameof(CurrentOrder),
        typeof(BO.Order),
        typeof(OrderWindow),
        new PropertyMetadata(null, OnCurrentOrderChanged));

        public BO.Order? CurrentOrder
        {
            get { return (BO.Order?)GetValue(CurrentOrderProperty); }
            set
            {
                SetValue(CurrentOrderProperty, value);

                // BO.Order doesn't necessarily implement INotifyPropertyChanged.
                // Nested bindings (CurrentOrder.*) refresh reliably when the reference is replaced.
                // This ensures the UI re-reads values even if BL returns the same instance.
                BindingOperations.GetBindingExpressionBase(this, CurrentOrderProperty)?.UpdateTarget();
            }
        }

        /// <summary>
        /// Called when the bound `CurrentOrder` changes.
        /// When the map is available, we regenerate the HTML and update the map.
        /// </summary>
        private static void OnCurrentOrderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is OrderWindow window && window._isWebViewInitialized)
            {
                // Refresh the map whenever the order details change.
                window.LoadMap();
            }
        }

        // Dependency Property for IsUpdateMode
        public static readonly DependencyProperty IsUpdateModeProperty =
      DependencyProperty.Register(
        nameof(IsUpdateMode),
        typeof(bool),
        typeof(OrderWindow),
        new PropertyMetadata(false));

        public bool IsUpdateMode
        {
            get { return (bool)GetValue(IsUpdateModeProperty); }
            set { SetValue(IsUpdateModeProperty, value); }
        }

        /// <summary>
        /// Constructor for OrderWindow
        /// </summary>
        /// <param name="orderId">Order ID (0 for Add mode, >0 for Update mode)</param>
        /// <param name="requesterId">ID of the manager making the request</param>
        public OrderWindow(int orderId = 0, int requesterId = 0)
        {
            _orderId = orderId;
            _requesterId = requesterId;

            InitializeComponent();
            InitializeWebView();

            if (orderId == 0)
            {
                // Add Mode
                ButtonText = "✓ Add Order";
                IsUpdateMode = false;

                // Create minimal empty order for UI binding
                CurrentOrder = new BO.Order
                {
                    OrderId = 0,
                    OrderOpenTime = s_bl.Admin.GetClock(),
                    OrderType = BO.OrderType.Pots,
                    CustomerName = string.Empty,
                    CustomerPhone = string.Empty,
                    Address = string.Empty,
                    Description = string.Empty,
                    Latitude = 0,
                    Longitude = 0,
                    AirDistance = 0,
                    Weight = 0,
                    IsBreakable = false
                };
            }
            else
            {
                // Update Mode
                ButtonText = "✓ Update Order";
                IsUpdateMode = true;

                try
                {
                    CurrentOrder = s_bl.Order.GetOrderDetails(_orderId, _requesterId);

                    if (CurrentOrder == null)
                    {
                        UiMessages.Error(
                          "We couldn't find this order. The window will now close.",
                          "Order");
                        Close();
                        return;
                    }

                    // Disable Cancel Order button if order is closed (cancelled, delivered, etc.)
                    if (btnCancelOrder != null)
                    {
                        // Enable cancel button only if order is still cancelable
                        btnCancelOrder.IsEnabled = CurrentOrder.OrderStatus is BO.OrderStatus.Open or BO.OrderStatus.InTreatment;
                    }

                    // Register observer
                    s_bl.Order.AddObserver(OrderObserver);
                }
                catch (Exception ex)
                {
                    UiMessages.Error(ex,
                      "We couldn't load the order details. Please try again.",
                      "Order");
                    Close();
                }
            }
        }

        /// <summary>
        /// Initializes the WebView2 control.
        /// If the runtime is missing, disables map functionality (the rest of the window still works).
        /// </summary>
        private async void InitializeWebView()
        {
            try
            {
                // Ensure WebView2 runtime exists and initialize it.
                await mapWebView.EnsureCoreWebView2Async(null);
                _isWebViewInitialized = true;
                LoadMap();
            }
            catch (FileNotFoundException)
            {
                // WebView2 runtime isn't installed: map is optional.
                UiMessages.Warning(
                  "The map component isn't available on this computer (WebView2 Runtime is missing).\n\nYou can continue without the map.",
                  "Map");
                _isWebViewInitialized = false;
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                  "We couldn't load the map. You can continue without it.",
                  "Map");
                _isWebViewInitialized = false;
            }
        }

        /// <summary>
        /// Produces and navigates WebView2 to a dynamic HTML document containing a Leaflet map.
        /// This call may geocode the company address (best-effort) for better centering.
        /// </summary>
        private async void LoadMap()
        {
            if (!_isWebViewInitialized || CurrentOrder == null)
                return;

            try
            {
                // Use configured company address; fall back to Jerusalem if missing.
                var config = s_bl.Admin.GetConfig();
                string companyAddress = string.IsNullOrWhiteSpace(config.CompanyAddress) ? "Jerusalem, Israel" : config.CompanyAddress;

                // Default company coords (used if company address cannot be geocoded).
                double companyLat = 31.7683;
                double companyLon = 35.2137;

                // Geocode company location (optional; failures fall back to defaults).
                var companyCoords = await global::Helpers.Tools.GetCoordinatesFromAddressAsync(companyAddress);
                if (companyCoords.HasValue)
                {
                    companyLat = companyCoords.Value.Latitude;
                    companyLon = companyCoords.Value.Longitude;
                }

                // Order location is by lat/lon; if not available yet, fall back to company.
                double orderLat = CurrentOrder.Latitude != 0 ? CurrentOrder.Latitude : companyLat;
                double orderLon = CurrentOrder.Longitude != 0 ? CurrentOrder.Longitude : companyLon;
                string orderAddress = string.IsNullOrWhiteSpace(CurrentOrder.Address) ? "(No order address)" : CurrentOrder.Address;

                // Generate local HTML with Leaflet map (offline rendering in WebView).
                string html = global::Helpers.Tools.GenerateMapHtml(
                  companyLat, companyLon, companyAddress,
                  orderLat, orderLon, orderAddress);

                mapWebView.NavigateToString(html);
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                  "We couldn't display the map.",
                  "Map");
            }
        }

        /// <summary>
        /// Observer method invoked by BL when order changes
        ///
        /// In update mode this keeps the status/history in sync while the simulator runs or other actions occur.
        /// </summary>
        private readonly ObserverMutex _orderObserverMutex = new(); //stage7

        private void OrderObserver()
        {
            #region Stage7 (for multithreading)
            // Throttle repeated observer callbacks and avoid overlapping refreshes.
            if (_orderObserverMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            _ = Dispatcher.BeginInvoke(async () =>
            {
                if (CurrentOrder?.OrderId is int id && id != 0)
                {
                    try
                    {
                        CurrentOrder = s_bl.Order.GetOrderDetails(id, _requesterId);
                    }
                    catch (BO.BlDoesNotExistException)
                    {
                        UiMessages.Info("This order was deleted.", "Order");
                        Close();
                    }
                }

                if (await _orderObserverMutex.UnsetLoadInProgressAndCheckRestartRequested())
                    OrderObserver();
            });
            #endregion Stage7 (for multithreading)
        }

        /// <summary>
        /// Detaches order observer when the window closes.
        /// </summary>
        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            if (IsUpdateMode && CurrentOrder?.OrderId > 0)
            {
                s_bl.Order.RemoveObserver(OrderObserver);
            }
        }

        /// <summary>
        /// Save button:
        /// - Add => `AddOrderAsync`
        /// - Update => `UpdateOrderDetailsAsync`
        /// BL is responsible for validation, geocoding, and persisting to DAL.
        /// </summary>
        private async void btnAddUpdate_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentOrder == null) return;

            try
            {
                if (ButtonText.Contains("Add"))
                {
                    // BL validates, geocodes address, caches route distances, and stores the order.
                    await s_bl.Order.AddOrderAsync(CurrentOrder, _requesterId);
                    UiMessages.Info("The order was added.", "Order");
                    Close(); // Close window after successful add
                }
                else
                {
                    // BL validates, geocodes if address changed, and updates the order.
                    await s_bl.Order.UpdateOrderDetailsAsync(CurrentOrder, _requesterId);
                    UiMessages.Info("The order was updated.", "Order");
                    Close(); // Close window after successful update
                }
            }
            catch (BO.BlBadAddress ex)
            {
                UiMessages.Warning(UiMessages.ToUserMessage(ex), "Check the address");
            }
            catch (BO.BlInvalidValueException ex)
            {
                UiMessages.Warning(UiMessages.ToUserMessage(ex), "Check your details");
            }
            catch (BO.BlNullPropertyException ex)
            {
                UiMessages.Warning(UiMessages.ToUserMessage(ex), "Missing information");
            }
            catch (BO.BlInvalidEntityException ex)
            {
                UiMessages.Warning(UiMessages.ToUserMessage(ex), "Check your details");
            }
            catch (BO.BlInvalidPerformanceWhileSimulatorRunningException ex)
            {
                // BL blocks writes while simulator is running (Stage7).
                UiMessages.Warning(ex.Message, "Simulator Running");
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                  "We couldn't save the order. Please try again.",
                  "Order");
            }
        }

        /// <summary>
        /// Cancels the current order (manager-only; BL enforces rules).
        /// Only allowed for orders in Open/InTreatment.
        /// </summary>
        private void btnCancelOrder_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentOrder == null) return;

            if (CurrentOrder.OrderStatus is not (BO.OrderStatus.Open or BO.OrderStatus.InTreatment))
            {
                UiMessages.Warning("Only orders in 'Open' or 'InTreatment' status can be cancelled.", "Order");
                return;
            }

            var confirm = UiMessages.Confirm(
              $"Cancel order #{CurrentOrder.OrderId}?\n\nThis action cannot be undone.",
              "Cancel order");

            if (!confirm)
                return;

            try
            {
                s_bl.Order.CancelOrder(CurrentOrder.OrderId, _requesterId);
                UiMessages.Info("The order was cancelled.", "Order");
                Close();
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                  "We couldn't cancel the order. Please try again.",
                  "Order");
            }
        }

        /// <summary>
        /// Close the window and return to the caller.
        /// </summary>
        private void btnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
