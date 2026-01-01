using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace PL.Order
{
    /// <summary>
    /// Interaction logic for OrderWindow.xaml
    /// </summary>
    public partial class OrderWindow : Window
    {
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        private int _orderId;
        private int _requesterId;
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
            set { SetValue(CurrentOrderProperty, value); }
        }

        private static void OnCurrentOrderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is OrderWindow window && window._isWebViewInitialized)
            {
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
                // Update Mode - Get order from BL
                ButtonText = "✓ Update Order";
                IsUpdateMode = true;

                try
                {
                    CurrentOrder = s_bl.Order.GetOrderDetails(_orderId, _requesterId);

                    if (CurrentOrder == null)
                    {
                        MessageBox.Show(
                          "The requested order could not be found.\n\nThe window will now close.",
                          "Order Not Found",
                          MessageBoxButton.OK,
                          MessageBoxImage.Error);
                        this.Close();
                        return;
                    }

                    // Disable Cancel Order button if order is closed (cancelled, delivered, etc.)
                    if (btnCancelOrder != null)
                    {
                        // Enable cancel button only if order is in "Delivered" status (active/open order)
                        btnCancelOrder.IsEnabled = (CurrentOrder.OrderStatus == BO.OrderStatus.Delivered);
                    }

                    // Register observer
                    s_bl.Order.AddObserver(OrderObserver);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                      $"Error loading order:\n\n{ex.Message}",
                      "Load Error",
                      MessageBoxButton.OK,
                      MessageBoxImage.Error);
                    this.Close();
                }
            }
        }

        private async void InitializeWebView()
        {
            try
            {
                await mapWebView.EnsureCoreWebView2Async(null);
                _isWebViewInitialized = true;
                LoadMap();
            }
            catch (FileNotFoundException)
            {
                MessageBox.Show(
                  "WebView2 Runtime is not installed.\n\nPlease install Microsoft Edge WebView2 Runtime.",
                  "Map Unavailable",
                  MessageBoxButton.OK,
                  MessageBoxImage.Warning);
                _isWebViewInitialized = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to initialize map: {ex.Message}", "Map Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                _isWebViewInitialized = false;
            }
        }

        private void LoadMap()
        {
            if (!_isWebViewInitialized || CurrentOrder == null)
                return;

            try
            {
                var config = s_bl.Admin.GetConfig();
                string companyAddress = string.IsNullOrWhiteSpace(config.CompanyAddress) ? "Jerusalem, Israel" : config.CompanyAddress;

                double companyLat = 31.7683;
                double companyLon = 35.2137;
                var companyCoords = Helpers.Tools.GetCoordinatesFromAddress(companyAddress);
                if (companyCoords.HasValue)
                {
                    companyLat = companyCoords.Value.Latitude;
                    companyLon = companyCoords.Value.Longitude;
                }

                // Order location is by lat/lon (fallback to company if missing)
                double orderLat = CurrentOrder.Latitude != 0 ? CurrentOrder.Latitude : companyLat;
                double orderLon = CurrentOrder.Longitude != 0 ? CurrentOrder.Longitude : companyLon;
                string orderAddress = string.IsNullOrWhiteSpace(CurrentOrder.Address) ? "(No order address)" : CurrentOrder.Address;

                string html = Helpers.Tools.GenerateMapHtml(
                  companyLat, companyLon, companyAddress,
                  orderLat, orderLon, orderAddress);

                mapWebView.NavigateToString(html);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading map: {ex.Message}", "Map Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// Observer method invoked by BL when order changes
        /// </summary>
        private void OrderObserver()
        {
            Dispatcher.Invoke(() =>
            {
                if (CurrentOrder?.OrderId is int id && id != 0)
                {
                    try
                    {
                        CurrentOrder = s_bl.Order.GetOrderDetails(id, _requesterId);
                    }
                    catch (BO.BlDoesNotExistException)
                    {
                        MessageBox.Show("This order has been deleted.", "Order Deleted", MessageBoxButton.OK, MessageBoxImage.Information);
                        this.Close();
                    }
                }
            });
        }

        /// <summary>
        /// Unregister observer when window closes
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
        /// Event handler for Add/Update button - BL handles ALL logic
        /// </summary>
        private void btnAddUpdate_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentOrder == null) return;

            try
            {
                if (ButtonText.Contains("Add"))
                {
                    // BL will validate, calculate coordinates from address using API, and save
                    s_bl.Order.AddOrder(CurrentOrder, _requesterId);
                    MessageBox.Show("Order added successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    // BL will validate, detect address changes, recalculate coordinates if needed, and update
                    s_bl.Order.UpdateOrderDetails(CurrentOrder, _requesterId);
                    MessageBox.Show("Order updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }

                // Reload from BL to show updated calculated values in UI
                if (CurrentOrder.OrderId > 0)
                {
                    CurrentOrder = s_bl.Order.GetOrderDetails(CurrentOrder.OrderId, _requesterId);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error:\n\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Event handler for Cancel Order button
        /// </summary>
        private void btnCancelOrder_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentOrder == null) return;

            var result = MessageBox.Show(
              $"Are you sure you want to cancel order {CurrentOrder.OrderId}?",
              "Confirm Cancel",
              MessageBoxButton.YesNo,
              MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    s_bl.Order.CancelOrder(CurrentOrder.OrderId, _requesterId);
                    MessageBox.Show("Order cancelled successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to cancel order:\n\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// Event handler for Back button
        /// </summary>
        private void btnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}