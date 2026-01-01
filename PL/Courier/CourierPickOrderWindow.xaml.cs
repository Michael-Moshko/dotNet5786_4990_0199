using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace PL.Courier
{
    /// <summary>
    /// Interaction logic for CourierPickOrderWindow.xaml
    /// Allows a courier to view and select available orders within their delivery range
    /// </summary>
    public partial class CourierPickOrderWindow : Window
    {
        // Static BL instance
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        // Private field to store current courier
        private readonly BO.Courier _currentCourier;
        private int _requesterId;

        // Dependency Property for OpenOrdersList
        public static readonly DependencyProperty OpenOrdersListProperty =
            DependencyProperty.Register(
                nameof(OpenOrdersList),
                typeof(IEnumerable<BO.OpenOrderInList>),
                typeof(CourierPickOrderWindow),
                new PropertyMetadata(null));

        public IEnumerable<BO.OpenOrderInList> OpenOrdersList
        {
            get { return (IEnumerable<BO.OpenOrderInList>)GetValue(OpenOrdersListProperty); }
            set { SetValue(OpenOrdersListProperty, value); }
        }

        // Dependency Property for Courier Name
        public static readonly DependencyProperty CourierNameProperty =
            DependencyProperty.Register(
                nameof(CourierName),
                typeof(string),
                typeof(CourierPickOrderWindow),
                new PropertyMetadata(string.Empty));

        public string CourierName
        {
            get { return (string)GetValue(CourierNameProperty); }
            set { SetValue(CourierNameProperty, value); }
        }

        /// <summary>
        /// Constructor for CourierPickOrderWindow
        /// </summary>
        /// <param name="currentCourier">The courier who is picking orders</param>
        /// <param name="requesterId">The ID of the user making the request (optional)</param>
        public CourierPickOrderWindow(BO.Courier currentCourier, int requesterId = 0)
        {
            _currentCourier = currentCourier ?? throw new ArgumentNullException(nameof(currentCourier));
            _requesterId = requesterId == 0 ? currentCourier.Id : requesterId;

            InitializeComponent();

            // Set courier name for display
            CourierName = _currentCourier.Name ?? $"Courier #{_currentCourier.Id}";
        }

        /// <summary>
        /// Window Loaded event handler - initializes data and registers observer
        /// </summary>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // Initial list load
                RefreshList();

                // Register observer for automatic updates when orders change
                s_bl.Order.AddObserver(OrderListObserver);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"CRITICAL ERROR in Window_Loaded:\n\n" +
                    $"Type: {ex.GetType().Name}\n" +
                    $"Message: {ex.Message}\n\n" +
                    $"StackTrace:\n{ex.StackTrace}\n\n" +
                    $"InnerException: {ex.InnerException?.Message ?? "None"}",
                    "Fatal Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                
                this.Close();
            }
        }

        /// <summary>
        /// Window Closed event handler - unregisters observer
        /// </summary>
        private void Window_Closed(object sender, EventArgs e)
        {
            // Unregister observer to prevent memory leaks
            s_bl.Order.RemoveObserver(OrderListObserver);
        }

        /// <summary>
        /// Observer method invoked when order list changes
        /// </summary>
        private void OrderListObserver()
        {
            // Update UI on the correct thread
            Dispatcher.Invoke(() => RefreshList());
        }

        /// <summary>
        /// Refreshes the open orders list with current filters and sorting
        /// </summary>
        private void RefreshList()
        {
            try
            {
                // ✅ Add detailed logging
                System.Diagnostics.Debug.WriteLine($"[RefreshList] Starting refresh for courier ID: {_currentCourier.Id}");
                
                // Get selected filter values
                BO.OrderType? filterByType = GetSelectedOrderType();
                System.Diagnostics.Debug.WriteLine($"[RefreshList] Filter by type: {filterByType?.ToString() ?? "NULL"}");
                
                BO.OpenOrderInListSortBy? sortBy = GetSelectedSortBy();
                System.Diagnostics.Debug.WriteLine($"[RefreshList] Sort by: {sortBy?.ToString() ?? "NULL"}");

                // Call BL to get open orders within courier's max distance
                System.Diagnostics.Debug.WriteLine($"[RefreshList] Calling BL.GetOpenOrdersForCourierSelection...");
                
                OpenOrdersList = s_bl.Order.GetOpenOrdersForCourierSelection(
                    requesterId: _requesterId,
                    courierId: _currentCourier.Id,
                    orderTypeToFilterBy: filterByType,
                    sortBy: sortBy);
                
                int count = OpenOrdersList?.Count() ?? 0;
                System.Diagnostics.Debug.WriteLine($"[RefreshList] Success! Retrieved {count} orders");
            }
            catch (BO.BlDoesNotExistException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RefreshList] ERROR - BlDoesNotExistException: {ex.Message}");
                MessageBox.Show(
                    $"Courier not found:\n\n{ex.Message}\n\nInner: {ex.InnerException?.Message ?? "None"}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                this.Close();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RefreshList] ERROR - {ex.GetType().Name}: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[RefreshList] StackTrace: {ex.StackTrace}");
                
                MessageBox.Show(
                    $"Error loading available orders:\n\n" +
                    $"Type: {ex.GetType().Name}\n" +
                    $"Message: {ex.Message}\n\n" +
                    $"StackTrace:\n{ex.StackTrace}\n\n" +
                    $"InnerException: {ex.InnerException?.Message ?? "None"}",
                    "Error Loading Orders",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Gets the selected order type from the filter ComboBox
        /// </summary>
        /// <returns>Selected OrderType or null if "All Types" is selected</returns>
        private BO.OrderType? GetSelectedOrderType()
        {
            // ✅ Add null check for ComboBox itself
            if (cmbOrderTypeFilter == null || cmbOrderTypeFilter.SelectedItem == null)
                return null;
            
            if (cmbOrderTypeFilter.SelectedItem is ComboBoxItem selectedItem)
            {
                string tag = selectedItem.Tag?.ToString() ?? "";
                
                if (string.IsNullOrEmpty(tag))
                    return null;

                if (Enum.TryParse<BO.OrderType>(tag, out var orderType))
                    return orderType;
            }

            return null;
        }

        /// <summary>
        /// Gets the selected sort option from the sort ComboBox
        /// </summary>
        /// <returns>Selected sort option</returns>
        private BO.OpenOrderInListSortBy? GetSelectedSortBy()
        {
            // ✅ Add null check for ComboBox itself
            if (cmbSortBy == null || cmbSortBy.SelectedItem == null)
                return BO.OpenOrderInListSortBy.AirDistance; // Default sort
            
            if (cmbSortBy.SelectedItem is ComboBoxItem selectedItem)
            {
                string tag = selectedItem.Tag?.ToString() ?? "";

                if (string.IsNullOrEmpty(tag))
                    return BO.OpenOrderInListSortBy.AirDistance; // Default sort

                if (Enum.TryParse<BO.OpenOrderInListSortBy>(tag, out var sortBy))
                    return sortBy;
            }

            return BO.OpenOrderInListSortBy.AirDistance; // Fallback default
        }

        /// <summary>
        /// Event handler for Order Type filter selection change
        /// </summary>
        private void CmbOrderTypeFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Only refresh if window is already loaded
            if (IsLoaded)
            {
                RefreshList();
            }
        }

        /// <summary>
        /// Event handler for Sort By selection change
        /// </summary>
        private void CmbSortBy_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Only refresh if window is already loaded
            if (IsLoaded)
            {
                RefreshList();
            }
        }

        /// <summary>
        /// Event handler for Refresh button click
        /// </summary>
        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            RefreshList();
        }

        /// <summary>
        /// Event handler for Pick Order button click
        /// Assigns the selected order to the current courier
        /// </summary>
        private void BtnPick_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag == null)
            {
                MessageBox.Show(
                    "Invalid order selection.",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            // Get the Order ID from the button's Tag
            int orderId = (int)button.Tag;

            try
            {
                // Find the order in the list to get its details
                var order = OpenOrdersList?.FirstOrDefault(o => o.OrderId == orderId);
                if (order == null)
                {
                    MessageBox.Show(
                        "Order not found.",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                // Confirm with the courier
                var result = MessageBox.Show(
                    $"Are you sure you want to pick this order?\n\n" +
                    $"Order ID: {order.OrderId}\n" +
                    $"Type: {order.OrderType}\n" +
                    $"Address: {order.DeliveryAddress}\n" +
                    $"Distance: {order.DeliveryAirDistance:F1} km\n" +
                    $"Estimated Time: {order.ActualTimeEstimate?.ToString(@"hh\:mm") ?? "N/A"}",
                    "Confirm Order Selection",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                    return;

                // Call BL to assign the order to this courier
                s_bl.Order.ChooseOrderForTreatment(
                    requesterId: _requesterId,
                    courierId: _currentCourier.Id,
                    orderId: orderId);

                // ✅ Force immediate UI refresh
                RefreshList();

                MessageBox.Show(
                    $"Order #{orderId} has been successfully assigned to you!\n\n" +
                    "The order will now appear in your active deliveries.",
                    "Order Picked Successfully",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (BO.BlDoesNotExistException ex)
            {
                MessageBox.Show(
                    $"Order not found:\n\n{ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                RefreshList();
            }
            catch (BO.BlInvalidActionException ex)
            {
                MessageBox.Show(
                    $"Cannot pick this order:\n\n{ex.Message}",
                    "Invalid Action",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                RefreshList();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"An unexpected error occurred:\n\n{ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
