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

namespace PL.Courier
{
    /// <summary>
    /// Interaction logic for CourierWindow.xaml
    /// </summary>
    public partial class CourierWindow : Window
    {
        // Static BL instance (following MainWindow pattern)
        static readonly BlApi.IBl s_bl = BlApi.Factory.Get();

        // Dependency Property for ButtonText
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

        // Dependency Property for CurrentCourier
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

        // Dependency Property for ID Tooltip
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

        // Dependency Properties for Password Visibility Toggle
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

        // ✅ NEW: Dependency Property for Courier Mode flag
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
        private int _requesterId; // The user performing the operation (from session/login)
        private bool _isPasswordVisible = false;

        public CourierWindow() : this(316586785, 316586785, true) // ✅ Courier Mode with Sarah Levi
        {
        }

        /// <summary>
        /// Constructor for CourierWindow
        /// </summary>
        /// <param name="id">Courier ID (0 for Add mode, non-zero for Update mode)</param>
        /// <param name="requesterId">ID of the user making the request (0 = auto-determine)</param>
        /// <param name="isCourierMode">True if courier is accessing their own profile, False if admin is managing</param>
        public CourierWindow(int id = 0, int requesterId = 0, bool isCourierMode = false)
        {
            _courierId = id;
            
            // ✅ Auto-determine requesterId: if Update mode and no requesterId provided, use courier's own ID
            _requesterId = (id != 0 && requesterId == 0) ? id : requesterId;
            
            // ✅ Set courier mode flag
            IsCourierMode = isCourierMode;
            
            InitializeComponent();

            // ✅ Configure UI visibility based on mode
            ConfigureUIForMode();

            // Set ButtonText and tooltip based on mode
            if (id == 0)
            {
                // Add Mode
                ButtonText = "✓ Add Courier";
                IdTooltip = "Enter a unique ID for the courier";
                
                CurrentCourier = new BO.Courier
                {
                    Id = 0,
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
                    CurrentCourier = s_bl.Courier.RequestCourier(_requesterId, id);
                    if (CurrentCourier == null)
                    {
                        MessageBox.Show(
                            "The requested courier could not be found.\n\nThe window will now close.",
                            "Courier Not Found",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                        this.Close();
                        return;
                    }
                    
                    passwordBox.Password = CurrentCourier.Password ?? string.Empty;
                    passwordTextBox.Text = CurrentCourier.Password ?? string.Empty;

                    // Register observer for this specific courier (Section 9e)
                    s_bl.Courier.AddObserver(CurrentCourier.Id, CourierObserver);
                }
                catch (BO.BlDoesNotExistException ex)
                {
                    MessageBox.Show(
                        $"Unable to load courier information.\n\n{ex.Message}",
                        "Load Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    this.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "An unexpected error occurred while loading courier data.\n\nPlease try again or contact support.",
                        "Load Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    this.Close();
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
                
                // Note: Finish Delivery section visibility is handled by NullToVisibilityConverter
                // binding to CurrentCourier.CourierOrderInProgress in XAML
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
            // Use Dispatcher to update UI from potentially background thread
            Dispatcher.Invoke(() =>
            {
                if (CurrentCourier?.Id is int id && id != 0)
                {
                    try
                    {
                        // Re-fetch the courier from BL to get latest data
                        var updatedCourier = s_bl.Courier.RequestCourier(_requesterId, id);
                        
                        if (updatedCourier != null)
                        {
                            CurrentCourier = updatedCourier;
                            
                            // Update password boxes with new data
                            passwordBox.Password = CurrentCourier.Password ?? string.Empty;
                            passwordTextBox.Text = CurrentCourier.Password ?? string.Empty;
                        }
                        else
                        {
                            // Courier no longer exists, close the window
                            MessageBox.Show(
                                "This courier has been deleted.",
                                "Courier Deleted",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);
                            this.Close();
                        }
                    }
                    catch (BO.BlDoesNotExistException)
                    {
                        // Courier was deleted, close the window
                        MessageBox.Show(
                            "This courier has been deleted.",
                            "Courier Deleted",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                        this.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            $"Error refreshing courier data:\n\n{ex.Message}",
                            "Refresh Error",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                    }
                }
            });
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
                    MessageBox.Show(
                        "Invalid courier data.",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }

                // Ensure password is set from the visible control
                if (_isPasswordVisible)
                {
                    CurrentCourier.Password = passwordTextBox.Text;
                }
                else
                {
                    CurrentCourier.Password = passwordBox.Password;
                }

                // Determine operation based on ButtonText (as per Section 9d requirement)
                if (ButtonText.Contains("Add"))
                {
                    // Add Mode - Call BL to add new courier
                    s_bl.Courier.AddCourier(_requesterId, CurrentCourier);
                    MessageBox.Show(
                        "Courier added successfully!",
                        "Success",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                else if (ButtonText.Contains("Update"))
                {
                    // Update Mode - Call BL to update existing courier
                    s_bl.Courier.UpdateCourier(_requesterId, CurrentCourier);
                    MessageBox.Show(
                        "Courier updated successfully!",
                        "Success",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(
                        "Invalid operation mode.",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }

                // Close window on success
                this.Close();
            }
            catch (BO.BlInvalidEntityException ex)
            {
                // Handle entity validation errors from BL
                MessageBox.Show(
                    $"Please check your input:\n\n{ex.Message}",
                    "Validation Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (BO.BlInvalidValueException ex)
            {
                // Handle invalid value errors from BL
                MessageBox.Show(
                    $"Invalid value provided:\n\n{ex.Message}",
                    "Validation Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (BO.BlNullPropertyException ex)
            {
                // Handle null property errors from BL
                MessageBox.Show(
                    $"Required field missing:\n\n{ex.Message}",
                    "Validation Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (BO.BlDoesNotExistException ex)
            {
                // Handle entity not found errors
                MessageBox.Show(
                    $"Courier not found:\n\n{ex.Message}",
                    "Not Found",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (BO.BlAlreadyExistsException ex)
            {
                // Handle duplicate entity errors
                MessageBox.Show(
                    $"This courier already exists:\n\n{ex.Message}",
                    "Duplicate Entry",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (BO.BlInvalidActionException ex)
            {
                // Handle invalid action errors
                MessageBox.Show(
                    $"This action cannot be performed:\n\n{ex.Message}",
                    "Invalid Action",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (ArgumentException ex)
            {
                // Handle argument exceptions
                MessageBox.Show(
                    $"Invalid input:\n\n{ex.Message}",
                    "Input Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                // Handle any unexpected errors
                MessageBox.Show(
                    $"An unexpected error occurred:\n\n{ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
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
                MessageBox.Show(
                    "No courier loaded.",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Open the history window for this courier
                new CourierHistoryWindow(CurrentCourier.Id, _requesterId).Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error opening delivery history:\n\n{ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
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
                MessageBox.Show(
                    "No courier loaded.",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // Check if courier already has an active order
            if (CurrentCourier.CourierOrderInProgress != null)
            {
                MessageBox.Show(
                    "You already have an active delivery in progress.\n\n" +
                    "Please complete your current delivery before picking a new order.",
                    "Active Delivery",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            try
            {
                // Open the pick order window
                new CourierPickOrderWindow(CurrentCourier, _requesterId).ShowDialog();
                
                // Refresh courier data after window closes to show any newly picked order
                CurrentCourier = s_bl.Courier.RequestCourier(_requesterId, CurrentCourier.Id);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error opening order selection:\n\n{ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Event handler for Finish Delivery button click.
        /// Completes the current delivery with the selected end status.
        /// </summary>
        private void btnFinishDelivery_Click(object sender, RoutedEventArgs e)
        {
            // Step 1: Validate that there's an active order
            if (CurrentCourier?.CourierOrderInProgress == null)
            {
                MessageBox.Show(
                    "No active delivery to finish.",
                    "No Active Delivery",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // Step 2: Get the selected status from the ComboBox
            if (cmbDeliveryStatus.SelectedItem == null)
            {
                MessageBox.Show(
                    "Please select a delivery end status.",
                    "Status Required",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var selectedStatus = (BO.OrderStatus)cmbDeliveryStatus.SelectedItem;

            // Step 3: Confirm with the user
            var result = MessageBox.Show(
                $"Are you sure you want to finish this delivery with status: {selectedStatus}?\n\n" +
                $"Order ID: {CurrentCourier.CourierOrderInProgress.OrderId}\n" +
                $"Delivery ID: {CurrentCourier.CourierOrderInProgress.DeliveryId}\n" +
                $"Address: {CurrentCourier.CourierOrderInProgress.OrderAddress}",
                "Confirm Finish Delivery",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                // Step 4: Call BL to finish the delivery with the selected status
                // Convert BO.OrderStatus to DO.OrderStatus
                var doStatus = (DO.OrderStatus)selectedStatus;
                
                s_bl.Order.FinishDeliveryWithStatus(
                    courierId: CurrentCourier.Id,
                    deliveryId: CurrentCourier.CourierOrderInProgress.DeliveryId,
                    status: doStatus);

                MessageBox.Show(
                    "Delivery finished successfully!",
                    "Success",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                // Step 5: Refresh the courier data to update UI
                // This will set CourierOrderInProgress to null, which will hide the order section
                CurrentCourier = s_bl.Courier.RequestCourier(_requesterId, CurrentCourier.Id);
                
                // Update password boxes after refresh
                passwordBox.Password = CurrentCourier.Password ?? string.Empty;
                passwordTextBox.Text = CurrentCourier.Password ?? string.Empty;
            }
            catch (BO.BlDoesNotExistException ex)
            {
                MessageBox.Show(
                    $"Delivery not found:\n\n{ex.Message}",
                    "Not Found",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (BO.BlInvalidActionException ex)
            {
                MessageBox.Show(
                    $"Cannot finish delivery:\n\n{ex.Message}",
                    "Invalid Action",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"An unexpected error occurred:\n\n{ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
