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
    /// Courier delivery history window.
    ///
    /// Purpose:
    /// - Display the courier's closed deliveries (`BO.ClosedDeliveryInList`) in a DataGrid.
    /// - Support filtering by order type and sorting by several columns.
    ///
    /// Binding:
    /// - DataContext is the window itself; code-behind exposes `DeliveriesList` and `CourierName`.
    ///
    /// Refresh:
    /// - Initial load on `Window_Loaded`.
    /// - Subscribes to BL order observer (Stage5) and refreshes automatically.
    /// - Uses `ObserverMutex` (Stage7) to avoid overlapping refreshes.
    /// </summary>
    public partial class CourierHistoryWindow : Window
    {
        // Static BL instance
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        // Private field to store courier ID
        private readonly int _courierId;
        private int _requesterId;

        // Dependency Property for DeliveriesList
        public static readonly DependencyProperty DeliveriesListProperty =
            DependencyProperty.Register(
                nameof(DeliveriesList),
                typeof(IEnumerable<BO.ClosedDeliveryInList>),
                typeof(CourierHistoryWindow),
                new PropertyMetadata(null));

        public IEnumerable<BO.ClosedDeliveryInList> DeliveriesList
        {
            get { return (IEnumerable<BO.ClosedDeliveryInList>)GetValue(DeliveriesListProperty); }
            set { SetValue(DeliveriesListProperty, value); }
        }

        // Dependency Property for Courier Name
        public static readonly DependencyProperty CourierNameProperty =
            DependencyProperty.Register(
                nameof(CourierName),
                typeof(string),
                typeof(CourierHistoryWindow),
                new PropertyMetadata(string.Empty));

        public string CourierName
        {
            get { return (string)GetValue(CourierNameProperty); }
            set { SetValue(CourierNameProperty, value); }
        }

        /// <summary>
        /// Constructor for CourierHistoryWindow
        /// </summary>
        /// <param name="courierId">The ID of the courier whose history to display</param>
        /// <param name="requesterId">The ID of the user requesting the history (optional)</param>
        public CourierHistoryWindow(int courierId, int requesterId = 0)
        {
            _courierId = courierId;
            _requesterId = requesterId == 0 ? courierId : requesterId;

            InitializeComponent();

            // Load courier name
            LoadCourierName();
        }

        /// <summary>
        /// Loads the courier name for display in the header
        /// </summary>
        private void LoadCourierName()
        {
            try
            {
                var courier = s_bl.Courier.RequestCourier(_requesterId, _courierId);
                CourierName = courier?.Name ?? $"Courier #{_courierId}";
            }
            catch
            {
                CourierName = $"Courier #{_courierId}";
            }
        }

        /// <summary>
        /// Window Loaded event handler - initializes data and registers observer
        /// </summary>
        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await RefreshListAsync();

            // Register observer for automatic updates
            s_bl.Order.AddObserver(DeliveryListObserver);
        }

        /// <summary>
        /// Window Closed event handler - unregisters observer
        /// </summary>
        private void Window_Closed(object sender, EventArgs e)
        {
            // Unregister observer to prevent memory leaks
            s_bl.Order.RemoveObserver(DeliveryListObserver);
        }

        /// <summary>
        /// Observer method invoked when delivery list changes
        /// </summary>
        private readonly ObserverMutex _deliveryListMutex = new(); //stage7

        private void DeliveryListObserver()
        {
            #region Stage7 (for multithreading)
            if (_deliveryListMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            _ = Dispatcher.BeginInvoke(async () =>
            {
                _ = RefreshListAsync();

                if (await _deliveryListMutex.UnsetLoadInProgressAndCheckRestartRequested())
                    DeliveryListObserver();
            });
            #endregion Stage7 (for multithreading)
        }

        /// <summary>
        /// Refreshes the delivery list with current filters and sorting
        /// </summary>
        private async Task RefreshListAsync()
        {
            try
            {
                BO.OrderType? filterByType = GetSelectedOrderType();
                BO.ClosedDeliveryInListSortBy? sortBy = GetSelectedSortBy();

                // This query is sync and should not do network calls; run on background to keep UI responsive.
                var list = await Task.Run(() => s_bl.Order.GetClosedDeliveriesList(
                    requesterId: _requesterId,
                    courierId: _courierId,
                    filterByType: filterByType,
                    sortBy: sortBy));

                DeliveriesList = list;
            }
            catch (BO.BlDoesNotExistException ex)
            {
                UiMessages.Error(ex,
                    "We couldn't find your courier profile. Please sign in again.",
                    "Delivery history");
                Close();
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                    "We couldn't load your delivery history. Please try again.",
                    "Delivery history");
            }
        }

        private void RefreshList()
        {
            _ = RefreshListAsync();
        }

        /// <summary>
        /// Gets the selected order type from the filter ComboBox
        /// </summary>
        /// <returns>Selected OrderType or null if "All Types" is selected</returns>
        private BO.OrderType? GetSelectedOrderType()
        {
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
        private BO.ClosedDeliveryInListSortBy? GetSelectedSortBy()
        {
            if (cmbSortBy.SelectedItem is ComboBoxItem selectedItem)
            {
                string tag = selectedItem.Tag?.ToString() ?? "";

                if (string.IsNullOrEmpty(tag))
                    return null;

                if (Enum.TryParse<BO.ClosedDeliveryInListSortBy>(tag, out var sortBy))
                    return sortBy;
            }

            return null;
        }

        /// <summary>
        /// Event handler for Order Type filter selection change
        /// </summary>
        private void CmbOrderTypeFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Only refresh if window is already loaded
            if (IsLoaded)
            {
                _ = RefreshListAsync();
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
                _ = RefreshListAsync();
            }
        }

        /// <summary>
        /// Event handler for Refresh button click
        /// </summary>
        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            _ = RefreshListAsync();
        }
    }
}
