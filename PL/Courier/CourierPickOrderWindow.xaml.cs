using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using PL.Helpers; //stage7

namespace PL.Courier
{
    /// <summary>
    /// Courier "Pick Order" window.
    ///
    /// Purpose:
    /// - Shows a list of currently available open orders the courier can take.
    /// - Supports filtering (order type) and sorting (distance, urgency, etc.).
    /// - Allows taking an order via a per-row "Pick" button.
    ///
    /// Binding:
    /// - DataContext is the window itself; code-behind exposes `OpenOrdersList` and `CourierName`.
    ///
    /// Refresh:
    /// - Initial load on `Window_Loaded`.
    /// - Subscribes to BL order observer (Stage5) to refresh when availability changes.
    /// - Uses `ObserverMutex` (Stage7) to avoid overlapping refreshes.
    /// </summary>
    public partial class CourierPickOrderWindow : Window
    {
        // Static BL instance (shared per window type).
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        // Courier whose context we are operating under (used for distance/range rules).
        private readonly BO.Courier _currentCourier;

        // Requester id controls permission checks in BL.
        // In courier self-mode, it equals courier id.
        private int _requesterId;

        // DependencyProperty used for binding the results list.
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

        // DependencyProperty used for displaying the current courier name in the UI.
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

        // Stage7: used to avoid overlapping refreshes when BL fires rapid observer callbacks.
        private readonly ObserverMutex _orderListMutex = new();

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

            // Shown in window header for better UX.
            CourierName = _currentCourier.Name ?? $"Courier #{_currentCourier.Id}";
        }

        /// <summary>
        /// Window Loaded event handler - initializes data and registers observer
        /// </summary>
        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // Initial load.
                await RefreshListAsync();

                // Subscribe to order-list changes so the window stays updated.
                s_bl.Order.AddObserver(OrderListObserver);
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                    "We couldn't load the available orders list. Please try again.",
                    "Orders");

                Close();
            }
        }

        /// <summary>
        /// Window Closed event handler - unregisters observer
        /// </summary>
        private void Window_Closed(object sender, EventArgs e)
        {
            // Always unsubscribe observers on close to avoid memory leaks.
            s_bl.Order.RemoveObserver(OrderListObserver);
        }

        /// <summary>
        /// Observer method invoked when order list changes
        /// </summary>
        private void OrderListObserver()
        {
            #region Stage7 (for multithreading)
            // Avoid overlapping refreshes; if another event comes while refreshing, rerun once.
            if (_orderListMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            _ = Dispatcher.BeginInvoke(async () =>
            {
                _ = RefreshListAsync();

                if (await _orderListMutex.UnsetLoadInProgressAndCheckRestartRequested())
                    OrderListObserver();
            });
            #endregion Stage7 (for multithreading)
        }

        /// <summary>
        /// Refreshes the open orders list with current filters and sorting
        /// </summary>
        private async Task RefreshListAsync()
        {
            try
            {
                // (Debug logging can stay for developers)
                System.Diagnostics.Debug.WriteLine($"[RefreshList] Starting refresh for courier ID: {_currentCourier.Id}");

                BO.OrderType? filterByType = GetSelectedOrderType();
                BO.OpenOrderInListSortBy? sortBy = GetSelectedSortBy();

                // BL call is synchronous but can be heavy (LINQ + DAL reads).
                // Run on the thread pool to keep UI responsive.
                var list = await Task.Run(() => s_bl.Order.GetOpenOrdersForCourierSelection(
                    requesterId: _requesterId,
                    courierId: _currentCourier.Id,
                    orderTypeToFilterBy: filterByType,
                    sortBy: sortBy));

                OpenOrdersList = list;
            }
            catch (BO.BlDoesNotExistException ex)
            {
                UiMessages.Error(ex,
                    "We couldn't find your courier profile. Please sign in again.",
                    "Orders");
                Close();
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                    "We couldn't load the available orders list. Please try again.",
                    "Orders");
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
                _ = RefreshListAsync();
        }

        /// <summary>
        /// Event handler for Sort By selection change
        /// </summary>
        private void CmbSortBy_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Only refresh if window is already loaded
            if (IsLoaded)
                _ = RefreshListAsync();
        }

        /// <summary>
        /// Event handler for Refresh button click
        /// </summary>
        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            _ = RefreshListAsync();
        }

        /// <summary>
        /// Event handler for Pick Order button click
        /// Assigns the selected order to the current courier
        /// </summary>
        private void BtnPick_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag == null)
            {
                UiMessages.Error("Please select an order and try again.", "Pick an order");
                return;
            }

            int orderId = (int)button.Tag;

            try
            {
                var order = OpenOrdersList?.FirstOrDefault(o => o.OrderId == orderId);
                if (order == null)
                {
                    UiMessages.Warning("We couldn't find the selected order. Please refresh and try again.", "Pick an order");
                    return;
                }

                var distanceText = order.DeliveryDistanceByCourier.HasValue
                    ? $"{order.DeliveryDistanceByCourier.Value:F1} km"
                    : $"{order.DeliveryAirDistance:F1} km (air distance)";

                var etaText = order.ActualTimeEstimate.HasValue
                    ? order.ActualTimeEstimate.Value.ToString(@"hh\:mm")
                    : "Not available";

                var confirm = UiMessages.Confirm(
                    $"Do you want to take this order?\n\n" +
                    $"Order: {order.OrderId}\n" +
                    $"Type: {order.OrderType}\n" +
                    $"Address: {order.DeliveryAddress}\n" +
                    $"Distance: {distanceText}\n" +
                    $"Estimated travel time: {etaText}",
                    "Confirm order");

                if (!confirm)
                    return;

                s_bl.Order.ChooseOrderForTreatment(
                    requesterId: _requesterId,
                    courierId: _currentCourier.Id,
                    orderId: orderId);

                // BL notifies observers; also refresh this window immediately.
                RefreshList();

                UiMessages.Info(
                    $"You have taken order #{orderId}.\n\nYou can now see it in your active delivery.",
                    "Order taken");
            }
            catch (BO.BlDoesNotExistException ex)
            {
                UiMessages.Error(ex,
                    "This order is no longer available. Please refresh the list.",
                    "Pick an order");
                RefreshList();
            }
            catch (BO.BlInvalidActionException ex)
            {
                UiMessages.Warning(
                    ex.Message,
                    "Pick an order");
                RefreshList();
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                    "We couldn't take the order. Please try again.",
                    "Pick an order");
            }
        }

        private void RefreshList()
        {
            _ = RefreshListAsync();
        }
    }
}
