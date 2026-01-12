using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PL.Helpers; //stage7

namespace PL.Courier
{
    /// <summary>
    /// Interaction logic for CourierListWindow.xaml
    /// </summary>
    public partial class CourierListWindow : Window
    {
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();
        private int _requesterId;

        public BO.CourierInList? SelectedCourier { get; set; }
        
        /// <summary>
        /// Constructor for CourierListWindow
        /// </summary>
        /// <param name="requesterId">ID of the user (manager or courier) requesting access</param>
        public CourierListWindow(int requesterId)
        {
            _requesterId = requesterId;
            
            InitializeComponent();
            UpdateCourierList();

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

                CourierList = s_bl.Courier.GetAllCouriers(_requesterId, isActive, null);
            }
            catch (BO.BlInvalidActionException ex)
            {
                UiMessages.Error(ex,
                    "You don't have permission to view the couriers list.",
                    "Couriers");
                Close();
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                    "We couldn't load the couriers list. Please try again.",
                    "Couriers");
            }
        }

        private readonly ObserverMutex _courierListMutex = new(); //stage7

        private void CourierListObserver()
        {
            #region Stage7 (for multithreading)
            if (_courierListMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            _ = Dispatcher.BeginInvoke(async () =>
            {
                UpdateCourierList();

                if (await _courierListMutex.UnsetLoadInProgressAndCheckRestartRequested())
                    CourierListObserver();
            });
            #endregion Stage7 (for multithreading)
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            s_bl.Courier.RemoveObserver(CourierListObserver);
        }

        private void CourierListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (SelectedCourier != null)
            {
                // Pass requester ID to CourierWindow
                new CourierWindow(SelectedCourier.CourierID, _requesterId).Show();
            }
        }

        private void btnAddCourier_Click(object sender, RoutedEventArgs e)
        {
            // Pass requester ID to CourierWindow for Add mode
            new CourierWindow(0, _requesterId).Show();
        }

        private void btnDeleteCourier_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button button && button.DataContext is BO.CourierInList courier)
                {
                    var result = MessageBox.Show(
                        $"Delete courier '{courier.CourierName}' (ID: {courier.CourierID})?\n\nThis action cannot be undone.",
                        "Delete courier",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (result != MessageBoxResult.Yes)
                        return;

                    try
                    {
                        s_bl.Courier.DeleteCourier(_requesterId, courier.CourierID);
                        UiMessages.Info("The courier was deleted.", "Couriers");
                        UpdateCourierList();
                    }
                    catch (BO.BlInvalidActionException ex)
                    {
                        UiMessages.Error(ex,
                            "You don't have permission to delete couriers.",
                            "Couriers");
                    }
                    catch (Exception ex)
                    {
                        UiMessages.Error(ex,
                            "We couldn't delete the courier. Please try again.",
                            "Couriers");
                    }
                }
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                    "Something went wrong. Please try again.",
                    "Couriers");
            }
        }    

        private void ListViewItem_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is ListView listView)
            {
                var hitTest = VisualTreeHelper.HitTest(listView, e.GetPosition(listView));
                if (hitTest != null)
                {
                    var item = FindAncestor<ListViewItem>((DependencyObject)hitTest.VisualHit);

                    if (item?.DataContext is BO.CourierInList selectedCourier)
                    {
                        try
                        {
                            CourierWindow courierWindow = new CourierWindow(selectedCourier.CourierID, _requesterId);
                            courierWindow.ShowDialog();

                            UpdateCourierList();
                        }
                        catch (Exception ex)
                        {
                            UiMessages.Error(ex,
                                "We couldn't open the courier details. Please try again.",
                                "Couriers");
                        }
                    }
                }
            }
        }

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
