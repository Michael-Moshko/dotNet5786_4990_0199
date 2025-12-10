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
        
        public CourierListWindow()
        {
            InitializeComponent();
            UpdateCourierList();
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
            // This method can be removed if CourierFilter is properly bound with UpdateSourceTrigger=PropertyChanged
            // The OnCourierFilterChanged callback already handles updates
            // But if kept for explicit handling:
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

       

        private void btnDeleteCourier_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is BO.CourierInList selectedCourier)
            {
                MessageBoxResult result = MessageBox.Show(
                    $"Are you sure you want to delete courier '{selectedCourier.CourierName}' (ID: {selectedCourier.CourierID})?",
                    "Confirm Deletion",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        s_bl.Courier.DeleteCourier(0, selectedCourier.CourierID);                      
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
