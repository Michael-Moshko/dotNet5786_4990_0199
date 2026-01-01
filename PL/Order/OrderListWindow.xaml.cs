using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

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

                if (dgOrders != null)
                {
                    dgOrders.ItemsSource = OrderList;
                }
            }
            catch (BO.BlInvalidActionException ex)
            {
                MessageBox.Show(
                    $"Permission denied:\n\n{ex.Message}\n\nYou don't have access to order management.",
                    "Access Denied",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading orders: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void cmbStatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                string content = selectedItem.Content.ToString() ?? string.Empty;

                OrderStatusFilter = content switch
                {
                    "Delivered" => BO.OrderStatus.Delivered,
                    "Cancelled" => BO.OrderStatus.Cancelled,
                    "Customer Unfound" => BO.OrderStatus.CustomerUnfound,
                    "Refused By Customer" => BO.OrderStatus.RefusedByCustomer,
                    "Delivery Failed" => BO.OrderStatus.DeliveryFailed,
                    _ => null
                };
            }
        }

        private void cmbSortBy_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Binding handles the update automatically
        }

        private void OrderListObserver()
        {
            Dispatcher.Invoke(() =>
            {
                UpdateOrderList();
            });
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
                    // Pass requester ID to OrderWindow
                    new OrderWindow(SelectedOrder.OrderId, _requesterId).Show();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Error opening order window: {ex.Message}",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
        }

        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Pass requester ID to OrderWindow for Add mode
                new OrderWindow(0, _requesterId).Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button button && button.DataContext is BO.OrderInList order)
                {
                    var result = MessageBox.Show(
                        $"Are you sure you want to cancel order ID: {order.OrderId}?\n\nThis action cannot be undone.",
                        "Confirm Cancel Order",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (result == MessageBoxResult.Yes)
                    {
                        try
                        {
                            s_bl.Order.CancelOrder(order.OrderId, _requesterId);
                            MessageBox.Show(
                                "Order cancelled successfully.",
                                "Success",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);
                            UpdateOrderList();
                        }
                        catch (BO.BlInvalidActionException ex)
                        {
                            MessageBox.Show(
                                $"Permission denied:\n\n{ex.Message}\n\nYou don't have permission to cancel orders.",
                                "Access Denied",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(
                                $"Failed to cancel order: {ex.Message}",
                                "Error",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Unexpected error: {ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
