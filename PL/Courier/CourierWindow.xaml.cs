using System;
using System.Collections.Generic;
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
using PL.Helpers; //stage7

namespace PL.Courier
{
    /// <summary>
    /// Interaction logic for CourierWindow.xaml
    /// </summary>
    public partial class CourierWindow : Window
    {
        // Static BL instance (shared per window type).
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        // DP used for binding the main action button caption.
        public static readonly DependencyProperty ButtonTextProperty =
            DependencyProperty.Register(
                nameof(ButtonText),
                typeof(string),
                typeof(CourierWindow),
                new PropertyMetadata(string.Empty));

        public string ButtonText
        {
            get { return (string)GetValue(ButtonTextProperty); }
            set { SetValue(ButtonTextProperty, value); }
        }

        // DP used for binding the courier details form.
        public static readonly DependencyProperty CurrentCourierProperty =
            DependencyProperty.Register(
                nameof(CurrentCourier),
                typeof(BO.Courier),
                typeof(CourierWindow),
                new PropertyMetadata(null));

        public BO.Courier? CurrentCourier
        {
            get { return (BO.Courier?)GetValue(CurrentCourierProperty); }
            set { SetValue(CurrentCourierProperty, value); }
        }

        // Tooltip for the ID field (changes between Add/Update mode).
        public static readonly DependencyProperty IdTooltipProperty =
            DependencyProperty.Register(
                nameof(IdTooltip),
                typeof(string),
                typeof(CourierWindow),
                new PropertyMetadata(string.Empty));

        public string IdTooltip
        {
            get { return (string)GetValue(IdTooltipProperty); }
            set { SetValue(IdTooltipProperty, value); }
        }

        // Password reveal is implemented by toggling between PasswordBox and TextBox.
        public static readonly DependencyProperty PasswordBoxVisibilityProperty =
            DependencyProperty.Register(
                nameof(PasswordBoxVisibility),
                typeof(Visibility),
                typeof(CourierWindow),
                new PropertyMetadata(Visibility.Visible));

        public Visibility PasswordBoxVisibility
        {
            get { return (Visibility)GetValue(PasswordBoxVisibilityProperty); }
            set { SetValue(PasswordBoxVisibilityProperty, value); }
        }

        public static readonly DependencyProperty PasswordTextBoxVisibilityProperty =
            DependencyProperty.Register(
                nameof(PasswordTextBoxVisibility),
                typeof(Visibility),
                typeof(CourierWindow),
                new PropertyMetadata(Visibility.Collapsed));

        public Visibility PasswordTextBoxVisibility
        {
            get { return (Visibility)GetValue(PasswordTextBoxVisibilityProperty); }
            set { SetValue(PasswordTextBoxVisibilityProperty, value); }
        }

        // Flag that controls UI behavior:
        // - Courier mode: can pick/finish deliveries
        // - Admin mode: can edit administrative fields
        public static readonly DependencyProperty IsCourierModeProperty =
            DependencyProperty.Register(
                nameof(IsCourierMode),
                typeof(bool),
                typeof(CourierWindow),
                new PropertyMetadata(false));

        public bool IsCourierMode
        {
            get { return (bool)GetValue(IsCourierModeProperty); }
            set { SetValue(IsCourierModeProperty, value); }
        }

        private int _courierId;

        // Requester/session id used by BL for permissions:
        // - Manager can manage any courier
        // - Courier can manage only themselves
        private int _requesterId;

        private bool _isPasswordVisible = false;

        // Stage7: throttle observer-driven refreshes.
        private readonly ObserverMutex _courierObserverMutex = new();

        // Courier is not allowed to finish delivery with Cancelled (manager-only).
        private static readonly BO.DeliveryEndStatus[] s_allowedCourierEndStatuses = new[]
        {
            BO.DeliveryEndStatus.Delivered,
            BO.DeliveryEndStatus.RefusedByCustomer,
            BO.DeliveryEndStatus.CustomerUnfound,
            BO.DeliveryEndStatus.DeliveryFailed,
        };

        public CourierWindow() : this(316586785,316586785,true) // default demo courier
        {
        }

        /// <summary>
        /// Constructor for CourierWindow
        /// </summary>
        /// <param name="id">Courier ID (0 for Add mode, non-zero for Update mode)</param>
        /// <param name="requesterId">ID of the user making the request (0 = auto-determine)</param>
        /// <param name="isCourierMode">True if courier is accessing their own profile, False if admin is managing</param>
        public CourierWindow(int id =0, int requesterId =0, bool isCourierMode = false)
        {
            _courierId = id;

            // Auto-determine requester id: if opening self in update mode and requesterId not provided, default to courier id.
            _requesterId = (id !=0 && requesterId ==0) ? id : requesterId;

            IsCourierMode = isCourierMode;

            InitializeComponent();

            // Toggle visibility of courier-only buttons based on mode.
            ConfigureUIForMode();

            if (IsCourierMode)
            {
                // Populate finish delivery outcomes (no Cancelled).
                if (cmbDeliveryStatus != null)
                {
                    cmbDeliveryStatus.ItemsSource = s_allowedCourierEndStatuses;
                    cmbDeliveryStatus.SelectedIndex =0;
                }
            }

            if (id ==0)
            {
                // Add Mode
                ButtonText = "✓ Add Courier";
                IdTooltip = "Enter a unique ID for the courier";

                // Create minimal object for binding. BL performs validation on save.
                CurrentCourier = new BO.Courier
                {
                    Id =0,
                    IsActive = true,
                    StartWorkTime = s_bl.Admin.GetClock(),
                    VehicleType = BO.VehicleType.Bike
                };
            }
            else
            {
                // Update Mode
                ButtonText = "✓ Update Courier";
                IdTooltip = "ID cannot be changed";

                try
                {
                    // BL returns BO.Courier with decoded password for UI editing.
                    CurrentCourier = s_bl.Courier.RequestCourier(_requesterId, id);
                    if (CurrentCourier == null)
                    {
                        UiMessages.Error(
                            "We couldn't find this courier. The window will now close.",
                            "Courier");
                        Close();
                        return;
                    }

                    // Sync password fields for reveal/hide toggle.
                    passwordBox.Password = CurrentCourier.Password ?? string.Empty;
                    passwordTextBox.Text = CurrentCourier.Password ?? string.Empty;

                    // Subscribe to item observer so this window refreshes when courier changes.
                    s_bl.Courier.AddObserver(CurrentCourier.Id, CourierObserver);
                }
                catch (BO.BlDoesNotExistException ex)
                {
                    UiMessages.Error(ex,
                        "We couldn't load the courier details. Please try again.",
                        "Courier");
                    Close();
                }
                catch (Exception ex)
                {
                    UiMessages.Error(ex,
                        "We couldn't load the courier details. Please try again.",
                        "Courier");
                    Close();
                }
            }
        }

        /// <summary>
        /// Configures the UI elements visibility and behavior based on whether this is Admin or Courier mode
        /// </summary>
        private void ConfigureUIForMode()
        {
            if (IsCourierMode)
            {
                // ✅ Courier Mode: Show courier-specific operational buttons
                btnHistory.Visibility = Visibility.Visible;
                btnPickOrder.Visibility = Visibility.Visible;

                // Note: Finish Delivery section visibility is handled by BooleanToVisibilityConverter
                // binding to IsCourierMode in XAML
            }
            else
            {
                // ✅ Admin Mode: Hide courier operational buttons
                btnHistory.Visibility = Visibility.Collapsed;
                btnPickOrder.Visibility = Visibility.Collapsed;
            }
        }

        /// <summary>
        /// Observer method invoked by BL when the displayed courier is updated elsewhere.
        /// Refreshes the UI by re-fetching the courier data from BL.
        /// </summary>
        private void CourierObserver()
        {
            #region Stage7 (for multithreading)
            if (_courierObserverMutex.CheckAndSetLoadInProgressOrRestartRequired())
                return;

            _ = Dispatcher.BeginInvoke(async () =>
            {
                if (CurrentCourier?.Id is int id && id != 0)
                {
                    try
                    {
                        var updatedCourier = s_bl.Courier.RequestCourier(_requesterId, id);

                        if (updatedCourier != null)
                        {
                            CurrentCourier = updatedCourier;
                            passwordBox.Password = CurrentCourier.Password ?? string.Empty;
                            passwordTextBox.Text = CurrentCourier.Password ?? string.Empty;
                        }
                        else
                        {
                            UiMessages.Info("This courier was deleted.", "Courier");
                            Close();
                        }
                    }
                    catch (BO.BlDoesNotExistException)
                    {
                        UiMessages.Info("This courier was deleted.", "Courier");
                        Close();
                    }
                    catch (Exception ex)
                    {
                        UiMessages.Error(ex,
                            "We couldn't refresh the courier details. Please try again.",
                            "Courier");
                    }
                }

                if (await _courierObserverMutex.UnsetLoadInProgressAndCheckRestartRequested())
                    CourierObserver();
            });
            #endregion Stage7 (for multithreading)
        }

        /// <summary>
        /// Event handler called when the window is closed.
        /// Unregisters the observer to prevent memory leaks.
        /// </summary>
        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);

            // Unregister observer (Section 9e)
            if (CurrentCourier?.Id is int id && id != 0)
            {
                s_bl.Courier.RemoveObserver(id, CourierObserver);
            }
        }

        /// <summary>
        /// Event handler for PasswordBox password changes
        /// Updates the CurrentCourier.Password property when user types
        /// </summary>
        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (CurrentCourier != null && sender is PasswordBox pb)
            {
                CurrentCourier.Password = pb.Password;
                // Sync with TextBox for reveal functionality
                passwordTextBox.Text = pb.Password;
            }
        }

        /// <summary>
        /// Toggle password visibility between PasswordBox (masked) and TextBox (visible)
        /// </summary>
        private void BtnTogglePasswordVisibility_Click(object sender, RoutedEventArgs e)
        {
            _isPasswordVisible = !_isPasswordVisible;

            if (_isPasswordVisible)
            {
                // Show password in plain text
                PasswordBoxVisibility = Visibility.Collapsed;
                PasswordTextBoxVisibility = Visibility.Visible;
                eyeIcon.Text = "👁‍🗨"; // Eye with slash
                passwordTextBox.Focus();
            }
            else
            {
                // Hide password (show dots)
                PasswordBoxVisibility = Visibility.Visible;
                PasswordTextBoxVisibility = Visibility.Collapsed;
                eyeIcon.Text = "👁"; // Regular eye

                // Sync password back to PasswordBox
                passwordBox.Password = passwordTextBox.Text;
                passwordBox.Focus();
            }
        }

        /// <summary>
        /// Event handler for Add/Update button click.
        /// Performs add or update operation based on ButtonText value.
        /// </summary>
        private void btnAddUpdate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Validate that CurrentCourier is not null
                if (CurrentCourier == null)
                {
                    UiMessages.Error("Please fill in the courier details and try again.", "Courier");
                    return;
                }

                CurrentCourier.Password = _isPasswordVisible ? passwordTextBox.Text : passwordBox.Password;

                // Determine operation based on ButtonText (as per Section9d requirement)
                if (ButtonText.Contains("Add"))
                {
                    // Add Mode - Call BL to add new courier
                    s_bl.Courier.AddCourier(_requesterId, CurrentCourier);
                    UiMessages.Info("The courier was added.", "Courier");
                }
                else if (ButtonText.Contains("Update"))
                {
                    // Update Mode - Call BL to update existing courier
                    s_bl.Courier.UpdateCourier(_requesterId, CurrentCourier);
                    UiMessages.Info("Your changes were saved.", "Courier");

                    if (IsCourierMode)
                    {
                        CurrentCourier = s_bl.Courier.RequestCourier(_requesterId, CurrentCourier.Id);
                        passwordBox.Password = CurrentCourier.Password ?? string.Empty;
                        passwordTextBox.Text = CurrentCourier.Password ?? string.Empty;
                        return;
                    }
                }
                else
                {
                    UiMessages.Error("We couldn't determine what action to take. Please close the window and try again.", "Courier");
                    return;
                }

                Close();
            }
            catch (BO.BlInvalidEntityException ex)
            {
                UiMessages.Warning(UiMessages.ToUserMessage(ex), "Check your details");
            }
            catch (BO.BlInvalidValueException ex)
            {
                UiMessages.Warning(UiMessages.ToUserMessage(ex), "Check your details");
            }
            catch (BO.BlNullPropertyException ex)
            {
                UiMessages.Warning(UiMessages.ToUserMessage(ex), "Missing information");
            }
            catch (BO.BlDoesNotExistException ex)
            {
                UiMessages.Error(ex,
                    "We couldn't find this courier. It may have been deleted.",
                    "Courier");
            }
            catch (BO.BlAlreadyExistsException ex)
            {
                UiMessages.Warning(UiMessages.ToUserMessage(ex), "Courier already exists");
            }
            catch (BO.BlInvalidActionException ex)
            {
                UiMessages.Warning(UiMessages.ToUserMessage(ex), "Action not allowed");
            }
            catch (ArgumentException ex)
            {
                UiMessages.Warning(ex.Message, "Check your details");
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                    "Something went wrong while saving. Please try again.",
                    "Courier");
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// Event handler for Delivery History button click.
        /// Opens the CourierHistoryWindow to display completed deliveries.
        /// </summary>
        private void btnHistory_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentCourier == null)
            {
                UiMessages.Warning("Please open a courier first.", "Delivery history");
                return;
            }

            try
            {
                new CourierHistoryWindow(CurrentCourier.Id, _requesterId).Show();
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                    "We couldn't open the delivery history. Please try again.",
                    "Delivery history");
            }
        }

        /// <summary>
        /// Event handler for Pick Order button click.
        /// Opens the CourierPickOrderWindow to allow order selection.
        /// </summary>
        private void btnPickOrder_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentCourier == null)
            {
                UiMessages.Warning("Please open a courier first.", "Pick an order");
                return;
            }

            if (CurrentCourier.CourierOrderInProgress != null)
            {
                UiMessages.Info(
                    "You already have an active delivery.\n\nPlease finish it before taking a new order.",
                    "Active delivery");
                return;
            }

            try
            {
                new CourierPickOrderWindow(CurrentCourier, _requesterId).ShowDialog();
                CurrentCourier = s_bl.Courier.RequestCourier(_requesterId, CurrentCourier.Id);
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                    "We couldn't open the available orders list. Please try again.",
                    "Pick an order");
            }
        }

        /// <summary>
        /// Event handler for Finish Delivery button click.
        /// Completes the current delivery with the selected end status.
        /// </summary>
        private void btnFinishDelivery_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentCourier?.CourierOrderInProgress == null)
            {
                UiMessages.Warning("You don't have an active delivery to finish.", "Finish delivery");
                return;
            }

            if (cmbDeliveryStatus.SelectedItem == null)
            {
                UiMessages.Warning("Please select a delivery result.", "Finish delivery");
                return;
            }

            if (cmbDeliveryStatus.SelectedItem is not BO.DeliveryEndStatus selectedStatus)
            {
                UiMessages.Warning("Please select a valid delivery result.", "Finish delivery");
                return;
            }

            if (selectedStatus == BO.DeliveryEndStatus.Cancelled)
            {
                UiMessages.Warning("'Cancelled' can only be set by an administrator.", "Finish delivery");
                return;
            }

            var result = UiMessages.Confirm(
                $"Finish this delivery as '{selectedStatus}'?\n\n" +
                $"Order: {CurrentCourier.CourierOrderInProgress.OrderId}\n" +
                $"Delivery: {CurrentCourier.CourierOrderInProgress.DeliveryId}\n" +
                $"Address: {CurrentCourier.CourierOrderInProgress.OrderAddress}",
                "Finish delivery");

            if (!result)
                return;

            try
            {
                var doStatus = selectedStatus switch
                {
                    BO.DeliveryEndStatus.Delivered => DO.OrderStatus.Delivered,
                    BO.DeliveryEndStatus.RefusedByCustomer => DO.OrderStatus.RefusedByCustomer,
                    BO.DeliveryEndStatus.CustomerUnfound => DO.OrderStatus.CustomerUnfound,
                    BO.DeliveryEndStatus.DeliveryFailed => DO.OrderStatus.DeliveryFailed,
                    _ => throw new InvalidOperationException($"Unsupported delivery end status: {selectedStatus}")
                };

                s_bl.Order.FinishDeliveryWithStatus(
                    courierId: CurrentCourier.Id,
                    deliveryId: CurrentCourier.CourierOrderInProgress.DeliveryId,
                    status: doStatus);

                UiMessages.Info("The delivery was finished.", "Finish delivery");

                CurrentCourier = s_bl.Courier.RequestCourier(_requesterId, CurrentCourier.Id);
                passwordBox.Password = CurrentCourier.Password ?? string.Empty;
                passwordTextBox.Text = CurrentCourier.Password ?? string.Empty;
            }
            catch (BO.BlDoesNotExistException ex)
            {
                UiMessages.Error(ex,
                    "We couldn't find this delivery. It may have been updated already.",
                    "Finish delivery");
            }
            catch (BO.BlInvalidActionException ex)
            {
                UiMessages.Warning(ex.Message, "Finish delivery");
            }
            catch (Exception ex)
            {
                UiMessages.Error(ex,
                    "We couldn't finish the delivery. Please try again.",
                    "Finish delivery");
            }
        }
    }
}
