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
    /// Interaction logic for OrderListWindow.xaml
    /// </summary>
    public partial class OrderListWindow : Window
    {
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();
        private int _requesterId;

        public BO.OrderInList? SelectedOrder { get; set; }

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

        private void UpdateOrderList()
        {
            try
            {
                var orders = s_bl.Order.GetOrdersList(
                    requesterId: _requesterId,
                    filterBy: OrderStatusFilter.HasValue ? BO.OrderInListFilterBy.OrderStatus : null,
                    filterValue: OrderStatusFilter,
                    sortBy: OrderSortBy);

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

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            s_bl.Order.RemoveObserver(OrderListObserver);
        }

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

                    var result = MessageBox.Show(
                        $"Cancel order #{order.OrderId}?\n\nThis action cannot be undone.",
                        "Cancel order",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (result != MessageBoxResult.Yes)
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
