using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PL.Helpers; //stage7

namespace PL.Order
{
    /// <summary>
    /// Orders list window.
    ///
    /// Purpose:
    /// - Show a read-only list of orders (`BO.OrderInList`) for managers.
    /// - Provide quick filters (status) and sorting.
    /// - Allow double-click navigation to `OrderWindow` (details).
    /// - Allow creating a new order.
    ///
    /// Binding strategy:
    /// - This is code-behind driven (no full MVVM framework).
    /// - Uses DependencyProperties (`OrderList`, `OrderStatusFilter`, `ScheduleStatusFilter`, `OrderSortBy`) so XAML can bind.
    ///
    /// Refresh:
    /// - Subscribes to BL order list observer (Stage5).
    /// - Uses `ObserverMutex` (Stage7) to avoid overlapping list reloads.
    /// </summary>
    public partial class OrderListWindow : Window
    {
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();
        private int _requesterId;

        /// <summary>
        /// Bound to the selected item in the UI (used for opening details windows).
        /// Implemented as a DependencyProperty so SelectedItem TwoWay binding is reliable.
        /// </summary>
        public BO.OrderInList? SelectedOrder
        {
            get => (BO.OrderInList?)GetValue(SelectedOrderProperty);
            set => SetValue(SelectedOrderProperty, value);
        }

        public static readonly DependencyProperty SelectedOrderProperty =
            DependencyProperty.Register(
                nameof(SelectedOrder),
                typeof(BO.OrderInList),
                typeof(OrderListWindow),
                new PropertyMetadata(null));

        /// <summary>
        /// Constructor for OrderListWindow
        /// </summary>
        /// <param name="requesterId">ID of the user (manager or courier) requesting access</param>
        public OrderListWindow(int requesterId)
        {
            _requesterId = requesterId;

            InitializeComponent();

            OrderSortBy = BO.OrderInListSortBy.OrderId;

            UpdateOrderList();

            s_bl.Order.AddObserver(OrderListObserver);
        }

        public BO.OrderStatus? OrderStatusFilter
        {
            get { return (BO.OrderStatus?)GetValue(OrderStatusFilterProperty); }
            set { SetValue(OrderStatusFilterProperty, value); }
        }

        public static readonly DependencyProperty OrderStatusFilterProperty =
            DependencyProperty.Register("OrderStatusFilter", typeof(BO.OrderStatus?), typeof(OrderListWindow),
                new PropertyMetadata(null, OnOrderFilterChanged));

        public BO.ScheduleStatus? ScheduleStatusFilter
        {
            get { return (BO.ScheduleStatus?)GetValue(ScheduleStatusFilterProperty); }
            set { SetValue(ScheduleStatusFilterProperty, value); }
        }

        public static readonly DependencyProperty ScheduleStatusFilterProperty =
            DependencyProperty.Register(nameof(ScheduleStatusFilter), typeof(BO.ScheduleStatus?), typeof(OrderListWindow),
                new PropertyMetadata(null, OnOrderFilterChanged));

        private static void OnOrderFilterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is OrderListWindow window)
            {
                window.UpdateOrderList();
            }
        }

        public BO.OrderInListSortBy OrderSortBy
        {
            get { return (BO.OrderInListSortBy)GetValue(OrderSortByProperty); }
            set { SetValue(OrderSortByProperty, value); }
        }

        public static readonly DependencyProperty OrderSortByProperty =
            DependencyProperty.Register("OrderSortBy", typeof(BO.OrderInListSortBy), typeof(OrderListWindow),
                new PropertyMetadata(BO.OrderInListSortBy.OrderId, OnOrderSortByChanged));

        private static void OnOrderSortByChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is OrderListWindow window)
            {
                window.UpdateOrderList();
            }
        }

        public IEnumerable<BO.OrderInList> OrderList
        {
            get { return (IEnumerable<BO.OrderInList>)GetValue(OrderListProperty); }
            set { SetValue(OrderListProperty, value); }
        }

        public static readonly DependencyProperty OrderListProperty =
            DependencyProperty.Register("OrderList", typeof(IEnumerable<BO.OrderInList>), typeof(OrderListWindow), new PropertyMetadata(null));

        /// <summary>
        /// Allows a caller (MainWindow summary) to apply a pre-filtered view.
        /// Keeps existing UI behavior intact.
        /// </summary>
        public void ApplySummaryFilters(BO.OrderStatus orderStatus, BO.ScheduleStatus scheduleStatus)
        {
            OrderStatusFilter = orderStatus;
            ScheduleStatusFilter = scheduleStatus;

            // keep ComboBox in sync (best effort)
            if (cmbStatusFilter != null)
            {
                var statusText = orderStatus switch
                {
                    BO.OrderStatus.Open => "Open",
                    BO.OrderStatus.InTreatment => "In Treatment",
                    BO.OrderStatus.Cancelled => "Cancelled",
                    BO.OrderStatus.Delivered => "Delivered",
                    BO.OrderStatus.RefusedByCustomer => "Refused By Customer",
                    _ => "All Orders"
                };

                foreach (var item in cmbStatusFilter.Items.OfType<ComboBoxItem>())
                {
                    if (string.Equals(item.Content?.ToString(), statusText, StringComparison.OrdinalIgnoreCase))
                    {
                        cmbStatusFilter.SelectedItem = item;
                        break;
                    }
                }
            }
        }

        private void UpdateOrderList()
        {
            try
            {
                // BL supports a single filter; we fetch by one and (if needed) apply the second locally.
                BO.OrderInListFilterBy? filterBy = null;
                object? filterValue = null;

                if (OrderStatusFilter.HasValue)
                {
                    filterBy = BO.OrderInListFilterBy.OrderStatus;
                    filterValue = OrderStatusFilter.Value;
                }
                else if (ScheduleStatusFilter.HasValue)
                {
                    filterBy = BO.OrderInListFilterBy.ScheduleStatus;
                    filterValue = ScheduleStatusFilter.Value;
                }

                var orders = s_bl.Order.GetOrdersList(
   requesterId: _requesterId,
            filterBy: filterBy,
    filterValue: filterValue,
   sortBy: OrderSortBy);

                if (OrderStatusFilter.HasValue && ScheduleStatusFilter.HasValue)
                {
                    orders = orders.Where(o =>
                        o.OrderStatus == OrderStatusFilter.Value &&
                        o.ScheduleStatus == ScheduleStatusFilter.Value);
                }

                OrderList = orders;
            }
            catch (BO.BlInvalidActionException ex)
            {
                UiMessages.Error(ex,
        "You don't have permission to view orders.",
    "Orders");
                Close();
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                  "We couldn't load the orders list. Please try again.",
                     "Orders");
            }
        }

        private void cmbStatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                string content = selectedItem.Content.ToString() ?? string.Empty;

                // NOTE: schedule filter is not exposed in the UI yet, so clear it on manual (ComboBox) changes.
                ScheduleStatusFilter = null;

                OrderStatusFilter = content switch
                {
                    "Open" => BO.OrderStatus.Open,
                    "In Treatment" => BO.OrderStatus.InTreatment,
                    "Delivered" => BO.OrderStatus.Delivered,
                    "Cancelled" => BO.OrderStatus.Cancelled,
                    "Refused By Customer" => BO.OrderStatus.RefusedByCustomer,
                    _ => null
                };
            }
        }

        private void cmbSortBy_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Binding handles the update automatically
        }

        private readonly ObserverMutex _orderListMutex = new(); //stage7

        private void OrderListObserver()
        {
            #region Stage7 (for multithreading)
            if (_orderListMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            _ = Dispatcher.BeginInvoke(async () =>
            {
                UpdateOrderList();

                if (await _orderListMutex.UnsetLoadInProgressAndCheckRestartRequested())
                    OrderListObserver();
            });
            #endregion Stage7 (for multithreading)
        }

        /// <summary>
        /// Called when the window is closed to detach BL observers.
        /// Prevents memory leaks when windows are opened/closed repeatedly.
        /// </summary>
        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            s_bl.Order.RemoveObserver(OrderListObserver);
        }

        /// <summary>
        /// Double click handler: open `OrderWindow` for selected row.
        /// </summary>
        private void dgOrders_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (SelectedOrder != null)
            {
                try
                {
                    new OrderWindow(SelectedOrder.OrderId, _requesterId).Show();
                }
                catch (Exception ex)
                {
                    UiMessages.Error(ex,
                        "We couldn't open the order details. Please try again.",
                        "Orders");
                }
            }
        }

        /// <summary>
        /// Opens `OrderWindow` in "Add" mode (orderId=0).
        /// </summary>
        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                new OrderWindow(0, _requesterId).Show();
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                    "We couldn't open the new order window. Please try again.",
                    "Orders");
            }
        }

        /// <summary>
        /// Cancels the order represented by the clicked row.
        /// Only allowed for orders in Open/InTreatment.
        /// </summary>
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button button && button.DataContext is BO.OrderInList order)
                {
                    if (order.OrderStatus is not (BO.OrderStatus.Open or BO.OrderStatus.InTreatment))
                    {
                        UiMessages.Warning("Only orders in 'Open' or 'InTreatment' status can be cancelled.", "Orders");
                        return;
                    }

                    var confirm = UiMessages.Confirm(
                        $"Cancel order #{order.OrderId}?\n\nThis action cannot be undone.",
                        "Cancel order");

                    if (!confirm)
                        return;

                    try
                    {
                        s_bl.Order.CancelOrder(order.OrderId, _requesterId);
                        UiMessages.Info("The order was cancelled.", "Orders");
                        UpdateOrderList();
                    }
                    catch (BO.BlInvalidActionException ex)
                    {
                        UiMessages.Error(ex,
                            "You don't have permission to cancel orders.",
                            "Orders");
                    }
                    catch (Exception ex)
                    {
                        UiMessages.Error(ex,
                            "We couldn't cancel the order. Please try again.",
                            "Orders");
                    }
                }
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                    "Something went wrong. Please try again.",
                    "Orders");
            }
        }
    }
}
