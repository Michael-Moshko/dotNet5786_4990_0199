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
    /// Couriers list window (manager view).
    ///
    /// Purpose:
    /// - Show the list of couriers (`BO.CourierInList`).
    /// - Allow filtering by active state (All/Active/Inactive).
    /// - Navigate to courier details (`CourierWindow`) on double-click.
    /// - Allow adding a new courier.
    /// - Allow deleting a courier (with confirmation).
    ///
    /// Binding strategy:
    /// - Code-behind driven using DependencyProperties (`CourierFilter`, `CourierList`).
    ///
    /// Refresh strategy:
    /// - Subscribes to BL list observer (Stage5) and reloads list when couriers change.
    /// - Uses `ObserverMutex` (Stage7) to prevent overlapping reloads if BL sends many updates.
    /// </summary>
    public partial class CourierListWindow : Window
    {
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();
        private int _requesterId;

        /// <summary>
        /// Bound to the selected item in the UI (used for opening details windows).
        /// Implemented as a DependencyProperty so SelectedItem TwoWay binding is reliable.
        /// </summary>
        public BO.CourierInList? SelectedCourier
        {
            get => (BO.CourierInList?)GetValue(SelectedCourierProperty);
            set => SetValue(SelectedCourierProperty, value);
        }

        public static readonly DependencyProperty SelectedCourierProperty =
            DependencyProperty.Register(
                nameof(SelectedCourier),
                typeof(BO.CourierInList),
                typeof(CourierListWindow),
                new PropertyMetadata(null));

        /// <summary>
        /// Constructor for CourierListWindow
        /// </summary>
        /// <param name="requesterId">ID of the user (manager or courier) requesting access</param>
        public CourierListWindow(int requesterId)
        {
            // Requester id is used by BL for permission checks.
            _requesterId = requesterId;

            InitializeComponent();
            UpdateCourierList();

            // Subscribe to BL list observer so UI refreshes when couriers change.
            s_bl.Courier.AddObserver(CourierListObserver);
        }

        // DependencyProperty is used for ComboBox binding (no MVVM framework).
        public BO.CourierFilterBy CourierFilter
        {
            get { return (BO.CourierFilterBy)GetValue(CourierFilterProperty); }
            set { SetValue(CourierFilterProperty, value); }
        }

        public static readonly DependencyProperty CourierFilterProperty =
            DependencyProperty.Register(
                "CourierFilter",
                typeof(BO.CourierFilterBy),
                typeof(CourierListWindow),
                new PropertyMetadata(BO.CourierFilterBy.AllCouriers, OnCourierFilterChanged));

        private static void OnCourierFilterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CourierListWindow window)
            {
                // Refresh list whenever filter changes.
                window.UpdateCourierList();
            }
        }

        public IEnumerable<BO.CourierInList> CourierList
        {
            get { return (IEnumerable<BO.CourierInList>)GetValue(CourierListProperty); }
            set { SetValue(CourierListProperty, value); }
        }

        public static readonly DependencyProperty CourierListProperty =
            DependencyProperty.Register(
                "CourierList",
                typeof(IEnumerable<BO.CourierInList>),
                typeof(CourierListWindow),
                new PropertyMetadata(null));

        private void CourierFilterByChange(object sender, SelectionChangedEventArgs e)
        {
            // ComboBox selection is parsed into the enum and written into DP.
            if (sender is ComboBox comboBox && comboBox.SelectedItem != null)
            {
                if (Enum.TryParse<BO.CourierFilterBy>(comboBox.SelectedItem.ToString(), out var filterValue))
                {
                    CourierFilter = filterValue;
                }
            }
        }

        /// <summary>
        /// Loads couriers from BL according to the selected filter.
        /// Converts UI filter enum into nullable bool (null=all, true=active, false=inactive).
        /// </summary>
        private void UpdateCourierList()
        {
            try
            {
                // Translate UI enum into a nullable bool for BL filtering (
                // null => all, true => active, false => inactive).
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
                // Permission failure: close the window (manager-only screen).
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
            // Throttle rapid incoming observer callbacks and avoid overlapping loads.
            if (_courierListMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            _ = Dispatcher.BeginInvoke(async () =>
            {
                UpdateCourierList();

                // If changes were requested while we were loading, rerun once.
                if (await _courierListMutex.UnsetLoadInProgressAndCheckRestartRequested())
                    CourierListObserver();
            });
            #endregion Stage7
        }

        /// <summary>
        /// Detaches BL observer to prevent memory leaks.
        /// </summary>
        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);

            // Unsubscribe to prevent memory leaks when window closes.
            s_bl.Courier.RemoveObserver(CourierListObserver);
        }

        /// <summary>
        /// Opens courier details window in update mode for the selected row.
        /// </summary>
        private void CourierListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (SelectedCourier != null)
            {
                // Pass requester ID to CourierWindow
                new CourierWindow(SelectedCourier.CourierID, _requesterId).Show();
            }
        }

        /// <summary>
        /// Opens courier details window in add mode (id=0).
        /// </summary>
        private void btnAddCourier_Click(object sender, RoutedEventArgs e)
        {
            // Pass requester ID to CourierWindow for Add mode
            new CourierWindow(0, _requesterId).Show();
        }

        /// <summary>
        /// Deletes the courier represented by the clicked row (with confirmation).
        /// </summary>
        private void btnDeleteCourier_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button button && button.DataContext is BO.CourierInList courier)
                {
                    var confirm = UiMessages.Confirm(
                        $"Delete courier '{courier.CourierName}' (ID: {courier.CourierID})?\n\nThis action cannot be undone.",
                        "Delete courier");

                    if (!confirm)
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
