using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace PL.Courier
{
    /// <summary>
    /// Interaction logic for CourierListWindow.xaml
    /// </summary>
    public partial class CourierListWindow : Window
    {
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        // ✅ Task 10a: Property to hold selected courier (NOT a Dependency Property)
        public BO.CourierInList? SelectedCourier { get; set; }
        
        public CourierListWindow()
        {
            InitializeComponent();
            UpdateCourierList();

            // ✅ Register observer for list updates (automatic refresh)
            s_bl.Courier.AddObserver(CourierListObserver);
        }

        public BO.CourierFilterBy CourierFilter
        {
            get { return (BO.CourierFilterBy)GetValue(CourierFilterProperty); }
            set { SetValue(CourierFilterProperty, value); }
        }

        public static readonly DependencyProperty CourierFilterProperty =
            DependencyProperty.Register("CourierFilter", typeof(BO.CourierFilterBy), typeof(CourierListWindow), 
                new PropertyMetadata(BO.CourierFilterBy.AllCouriers, OnCourierFilterChanged));

        private static void OnCourierFilterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CourierListWindow window)
            {
                window.UpdateCourierList();
            }
        }

        public IEnumerable<BO.CourierInList> CourierList
        {
            get { return (IEnumerable<BO.CourierInList>)GetValue(CourierListProperty); }
            set { SetValue(CourierListProperty, value); }
        }

        public static readonly DependencyProperty CourierListProperty =
            DependencyProperty.Register("CourierList", typeof(IEnumerable<BO.CourierInList>), typeof(CourierListWindow), new PropertyMetadata(null));

        private void CourierFilterByChange(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem != null)
            {
                if (Enum.TryParse<BO.CourierFilterBy>(comboBox.SelectedItem.ToString(), out var filterValue))
                {
                    CourierFilter = filterValue;
                }
            }
        }

        private void UpdateCourierList()
        {
            try
            {
                bool? isActive = CourierFilter switch
                {
                    BO.CourierFilterBy.ActiveCouriers => true,
                    BO.CourierFilterBy.InactiveCouriers => false,
                    BO.CourierFilterBy.AllCouriers => null,
                    _ => null
                };

                CourierList = s_bl.Courier.GetAllCouriers(0, isActive, null);
                
                if (CourierListView != null)
                {
                    CourierListView.ItemsSource = CourierList;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading couriers: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

       
        /// <summary>
        /// Observer method invoked by BL when courier list changes.
        /// Automatically refreshes the list display.
        /// </summary>
        private void CourierListObserver()
        {
            Dispatcher.Invoke(() =>
            {
                UpdateCourierList();
            });
        }

        /// <summary>
        /// Unregister observer when window closes to prevent memory leaks.
        /// </summary>
        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            s_bl.Courier.RemoveObserver(CourierListObserver);
        }

        /// <summary>
        /// Task 10b: Event handler for ListView double-click.
        /// Opens CourierWindow in Update mode for the selected courier.
        /// </summary>
        private void CourierListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (SelectedCourier != null)
            {
                // Open CourierWindow in Update mode with the selected courier's ID
                new CourierWindow(SelectedCourier.CourierID, SelectedCourier.CourierID).Show();
            }
        }

        /// <summary>
        /// Task 10c: Event handler for Add button click.
        /// Opens CourierWindow in Add mode for creating a new courier.
        /// </summary>
        private void btnAddCourier_Click(object sender, RoutedEventArgs e)
        {
            // Open CourierWindow in Add mode (id = 0)
            new CourierWindow().Show();
        }

        /// <summary>
        /// Event handler for Delete button click.
        /// Deletes the selected courier after confirmation.
        /// </summary>
        private void btnDeleteCourier_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button button && button.DataContext is BO.CourierInList courier)
                {
                    var result = MessageBox.Show(
                        $"Are you sure you want to delete courier {courier.CourierName} (ID: {courier.CourierID})?",
                        "Confirm Delete",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (result == MessageBoxResult.Yes)
                    {
                        try
                        {
                            s_bl.Courier.DeleteCourier(0, courier.CourierID);
                            UpdateCourierList();
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(
                                $"Failed to delete courier: {ex.Message}",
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


        private void ListViewItem_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is ListView listView)
            {
                // Get the item that was clicked using the mouse position
                var hitTest = VisualTreeHelper.HitTest(listView, e.GetPosition(listView));
                if (hitTest != null)
                {
                    // Walk up the visual tree to find the ListViewItem
                    var item = FindAncestor<ListViewItem>((DependencyObject)hitTest.VisualHit);
                    
                    if (item?.DataContext is BO.CourierInList selectedCourier)
                    {
                        try
                        {
                            CourierWindow courierWindow = new CourierWindow(selectedCourier.CourierID, 0);
                            courierWindow.ShowDialog();
                            
                            UpdateCourierList();
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(
                                $"Failed to open courier window: {ex.Message}",
                                "Error",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
                        }
                    }
                }
            }
        }

        private void btnAddCourier_Click(object sender, RoutedEventArgs e)
        {
            int managerId = s_bl.Admin.GetConfig().ManagerId;
            new CourierWindow(0, managerId).Show();
            UpdateCourierList();
        }

        // Helper method to find ancestor of specific type
        private static T? FindAncestor<T>(DependencyObject current) where T : DependencyObject
        {
            while (current != null)
            {
                if (current is T ancestor)
                    return ancestor;
                
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }
    }
}
           
