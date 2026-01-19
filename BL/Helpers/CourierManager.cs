using DalApi;
namespace Helpers;

/// <summary>
/// Internal BL manager for courier-related business logic.
///
/// Responsibilities:
/// - Authentication for courier/manager logins (supports legacy plain-text and new RSA-encrypted passwords)
/// - Building BO view models (`CourierInList`, detailed `Courier`, `OrderInProgress`)
/// - Validation + DAL mapping for add/update/delete courier operations
/// - Periodic maintenance (auto-deactivate inactive couriers)
/// - Simulator routine (Stage7) that randomly assigns/completes deliveries
///
/// Concurrency:
/// - Uses `AdminManager.BlMutex` to serialize DAL access while simulator is running.
/// - Uses lightweight `AsyncMutex` flags to avoid running periodic/simulation routines concurrently.
/// </summary>
internal static class CourierManager
{
    internal static ObserverManager Observers = new(); //stage5
    private static IDal s_dal = Factory.Get; //stage4

    // Stage7: lightweight mutexes to avoid overlapping periodic/simulation work.
    private static readonly AsyncMutex s_periodicMutex = new();
    private static readonly Random s_rand = new();
    private static readonly AsyncMutex s_simulationMutex = new();

    /// <summary>
    /// Authentication entry point used by PL login.
    /// Returns logical user type string ("Courier"/"Manager") on success.
    /// </summary>
    internal static string GetUserType(int userId, string? userPassword)
    {
        // BL supports both old plain-text passwords and new RSA-encrypted(Base64) passwords.
        if (string.IsNullOrEmpty(userPassword))
            throw new BO.BlInvalidValueException("Password is required");

        lock (AdminManager.BlMutex) //stage7: prevent clashes with simulator and other writes
        {
            // Read all couriers once and query in-memory (DAL List/XML implementations).
            var allCouriers = s_dal.Courier.ReadAll();

            //1) Courier login: match ID in courier list.
            var courier = allCouriers.FirstOrDefault(c => c.Id == userId);
            if (courier != null)
            {
                // Decode stored password and compare to the typed one.
                var decodedPassword = DecodePassword(courier.Password);
                if (decodedPassword != userPassword)
                    throw new BO.BlInvalidValueException("Invalid credentials");

                return "Courier";
            }

            //2) Manager login: compare against Config manager credentials.
            if (s_dal.Config.ManagerId == userId)
            {
                var decodedManagerPassword = DecodePassword(s_dal.Config.ManagerPassword);
                if (decodedManagerPassword != userPassword)
                    throw new BO.BlInvalidValueException("Invalid credentials");

                return "Manager";
            }

            // Not a courier and not the manager.
            throw new BO.BlDoesNotExistException("User not found or invalid credentials");
        }
    }

    /// <summary>
    /// Returns count of delivered-on-time vs delivered-late for a courier.
    /// Used to populate performance columns in courier list/details screens.
    /// </summary>
    internal static (int onTime, int late) GetDeliveryStats(int courierId)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            // Stats are derived from historical deliveries (read-only computed values).
            var allDeliveries = s_dal.Delivery.ReadAll();
            var maxSupplyRange = s_dal.Config.MaxSupplyRange;

            // Only Delivered deliveries count to performance stats.
            var courierDeliveries = allDeliveries
                .Where(d => d.CourierId == courierId && d.Status == DO.OrderStatus.Delivered);

            int deliveredOnTime =0;
            int deliveredLate =0;

            // NOTE: foreach used here because we accumulate two counters (could be LINQ too).
            foreach (var delivery in courierDeliveries)
            {
                var duration = Tools.GetDeliveryDuration(delivery);
                if (duration <= maxSupplyRange)
                    deliveredOnTime++;
                else
                    deliveredLate++;
            }

            return (deliveredOnTime, deliveredLate);
        }
    }

    /// <summary>
    /// Projects a DAL courier into a list-row BO model (`CourierInList`).
    /// </summary>
    internal static BO.CourierInList CreateCourierInList(DO.Courier courier)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            var (onTime, late) = GetDeliveryStats(courier.Id);

            return new BO.CourierInList
            {
                CourierID = courier.Id,
                CourierName = courier.FullName,
                IsActive = courier.IsActive,
                CourierType = (BO.VehicleType)courier.CourierType,
                StartWorkTime = courier.StartWorkTime,
                TotalOrdersDeliveredInTime = onTime,
                TotalOrdersDeliveredLate = late,

                // Find active delivery, if any, and expose the current OrderId for UI.
                IdOfOrderInDelivery = s_dal.Delivery.ReadAll()
                                        .Where(d => d.CourierId == courier.Id && d.EndDeliveryTime == null)
                                        .Select(d => (int?)d.OrderId)
                                        .FirstOrDefault()
            };
        }
    }

    /// <summary>
    /// Returns an enumerable of couriers for list views.
    /// Note: materialization of the underlying DAL list may occur.
    /// </summary>
    internal static IEnumerable<BO.CourierInList> CreateEnumerableForCourierInList()
    {
        lock (AdminManager.BlMutex) //stage7
        {
            // Materialize courier list from DAL then project into BO.CourierInList.
            var allCouriers = s_dal.Courier.ReadAll();
            return allCouriers.Select(c => CreateCourierInList(c));
        }
    }

    /// <summary>
    /// Returns full courier details for courier details view.
    /// Password is decoded for display/editing; DAL stores encoded value.
    /// </summary>
    internal static BO.Courier CreateCourier(int CourierId)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            // Detailed courier view (BO.Courier) used in courier details window.
            var courier = s_dal.Courier.ReadAll().FirstOrDefault(d => d.Id == CourierId);
            if (courier == null)
                throw new BO.BlDoesNotExistException($"Courier with ID {CourierId} does not exist");

            // Password is decoded only for UI display/editing; DAL stores encoded value.
            string decodedPassword = Tools.DecryptFromBase64(courier.Password);

            return new BO.Courier
            {
                Id = courier.Id,
                Name = courier.FullName,
                Phone = courier.PhoneNumber,
                Email = courier.Email,
                Password = decodedPassword,
                IsActive = courier.IsActive,
                VehicleType = (BO.VehicleType)courier.CourierType,
                MaxDistance = courier.MaxDistance,
                StartWorkTime = courier.StartWorkTime,
                AmountOfDeliveriesMade = GetDeliveryStats(courier.Id).onTime,
                AmountOfDeliveriesMadeLate = GetDeliveryStats(courier.Id).late,
                CourierOrderInProgress = GetOrderInProgress(courier.Id)
            };
        }
    }

    /// <summary>
    /// Returns the current order in progress for a courier (active delivery without end time).
    /// Returns null if the courier has no active delivery.
    /// </summary>
    internal static BO.OrderInProgress? GetOrderInProgress(int courierId)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            // An order is "in progress" if there is a delivery with no EndDeliveryTime.
            var deliveryInProgress = s_dal.Delivery.ReadAll()
            .FirstOrDefault(d => d.CourierId == courierId && d.EndDeliveryTime == null);

            if (deliveryInProgress == null)
            {
                return null;
            }

            var order = s_dal.Order.Read(deliveryInProgress.OrderId);

            // Air distance is used for display and for ETA when cached route distance is not available.
            var deliveryAirDistance = Tools.CalculateAirDistance(
                order.Latitude,
                order.Longitude,
                s_dal.Config.Latitude,
                s_dal.Config.Longitude);

            return new BO.OrderInProgress
            {
                OrderId = deliveryInProgress.OrderId,
                DeliveryId = deliveryInProgress.Id,
                OrderType = (BO.OrderType)order.OrderType,
                OrderDocumentation = order.Description,
                OrderAddress = order.Address,
                OrderWeight = order.Weight,
                IsOrderBreakable = order.IsBreakable,

                // Kept as-is: duplicated distance call.
                DeliveryAirDistance = Tools.CalculateAirDistance(order.Latitude, order.Longitude, s_dal.Config.Latitude, s_dal.Config.Longitude),

                // If DAL did not store distance, treat as0 for UI.
                DeliveryDistanceByCourier = deliveryInProgress.DelvieryDistance ??0.0,

                DeliverName = order.CustomerName,
                DeliverPhone = order.CustomerPhone,
                OrderOpenTime = order.OrderTime,
                StartDeliverTime = deliveryInProgress.StartDeliveryTime,

                // ETA = startTime + (distance/speed). Uses airDistance as an approximation.
                EstimatedDeliveryTime = CalculateEstimatedDeliveryTime(
                    deliveryInProgress.StartDeliveryTime,
                    (BO.VehicleType)deliveryInProgress.shippingType,
                    deliveryAirDistance),

                // Latest allowed end time = start + MaxSupplyRange.
                LongestDeliveryTime = deliveryInProgress.StartDeliveryTime + s_dal.Config.MaxSupplyRange,

                // Derived current statuses.
                OrderStatusNow = CalculateOrderStatus(deliveryInProgress.OrderId),
                ScheduleStatusNow = CalculateScheduleStatus(deliveryInProgress.StartDeliveryTime),
                HowManyTimeStays = CalculateTimeRemaining(deliveryInProgress.StartDeliveryTime)
            };
        }
    }

    /// <summary>
    /// Estimates delivery end time based on configured average speed and given (air) distance.
    /// Used mostly for courier UI.
    /// </summary>
    internal static DateTime CalculateEstimatedDeliveryTime(DateTime startTime, BO.VehicleType vehicleType, double airDistance)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            // Convert vehicle type to configured average speed.
            var averageSpeedKmh = vehicleType switch
            {
                BO.VehicleType.Bike => s_dal.Config.BicycleAverageSpeedKmh,
                BO.VehicleType.Motorcycle => s_dal.Config.MotorcycleAverageSpeedKmh,
                BO.VehicleType.Car => s_dal.Config.CarAverageSpeedKmh,
                BO.VehicleType.Truck => s_dal.Config.TruckAverageSpeedKmh,
                _ => throw new BO.BlWrongEnumException($"Unknown vehicle type: {vehicleType}")
            };

            if (averageSpeedKmh <=0)
                throw new BO.BlInvalidValueException($"Invalid average speed configured for {vehicleType}");

            var travelTimeHours = airDistance / averageSpeedKmh;
            var travelTime = TimeSpan.FromHours(travelTimeHours);
            return startTime.Add(travelTime);
        }
    }

    /// <summary>
    /// Remaining time until delivery deadline (start + MaxSupplyRange) relative to system clock.
    /// </summary>
    internal static TimeSpan CalculateTimeRemaining(DateTime startDeliveryTime)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            var currentTime = s_dal.Config.Clock;
            var deadline = startDeliveryTime.Add(s_dal.Config.MaxSupplyRange);
            return deadline - currentTime;
        }
    }

    /// <summary>
    /// Schedule status for an active delivery based on elapsed time and RiskRange.
    /// </summary>
    internal static BO.ScheduleStatus CalculateScheduleStatus(DateTime startDeliveryTime)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            var currentTime = s_dal.Config.Clock;
            var maxSupplyRange = s_dal.Config.MaxSupplyRange;
            var riskRange = s_dal.Config.RiskRange;

            var timeElapsed = currentTime - startDeliveryTime;
            if (timeElapsed > maxSupplyRange)
                return BO.ScheduleStatus.Late;

            var timeRemaining = maxSupplyRange - timeElapsed;
            return timeRemaining <= riskRange ? BO.ScheduleStatus.InRisk : BO.ScheduleStatus.OnTime;
        }
    }

    /// <summary>
    /// Schedule status calculation that supports both active and closed deliveries.
    /// Null delivery => OnTime.
    /// </summary>
    internal static BO.ScheduleStatus CalculateScheduleStatusForDelivery(DO.Delivery? delivery)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            // Null => order has no deliveries yet; treat as OnTime by default.
            if (delivery == null)
                return BO.ScheduleStatus.OnTime;

            var maxSupplyRange = s_dal.Config.MaxSupplyRange;
            var riskRange = s_dal.Config.RiskRange;

            if (!delivery.EndDeliveryTime.HasValue)
            {
                // Active delivery: compute based on elapsed time.
                var currentTime = s_dal.Config.Clock;
                var timeElapsed = currentTime - delivery.StartDeliveryTime;
                if (timeElapsed > maxSupplyRange)
                    return BO.ScheduleStatus.Late;

                var timeRemaining = maxSupplyRange - timeElapsed;
                return timeRemaining <= riskRange ? BO.ScheduleStatus.InRisk : BO.ScheduleStatus.OnTime;
            }

            // Closed delivery: compare actual duration to max allowed duration.
            var actualDuration = delivery.EndDeliveryTime.Value - delivery.StartDeliveryTime;
            return actualDuration > maxSupplyRange ? BO.ScheduleStatus.Late : BO.ScheduleStatus.OnTime;
        }
    }

    /// <summary>
    /// Derived view of the order lifecycle for the courier UI.
    /// NOTE: this uses FirstOrDefault; if multiple deliveries exist, it may not pick the most recent.
    /// Kept as-is to avoid behavior changes.
    /// </summary>
    internal static BO.HowTheOrderIsDone CalculateOrderStatus(int orderId)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            var delivery = s_dal.Delivery.ReadAll().FirstOrDefault(d => d.OrderId == orderId);
            if (delivery == null)
                return BO.HowTheOrderIsDone.Opened;

            if (delivery.EndDeliveryTime.HasValue)
            {
                return delivery.Status switch
                {
                    DO.OrderStatus.Delivered => BO.HowTheOrderIsDone.Delivered,
                    DO.OrderStatus.Cancelled => BO.HowTheOrderIsDone.Cancelled,
                    DO.OrderStatus.RefusedByCustomer => BO.HowTheOrderIsDone.RefusedToTake,
                    DO.OrderStatus.CustomerUnfound => BO.HowTheOrderIsDone.Opened,
                    DO.OrderStatus.DeliveryFailed => BO.HowTheOrderIsDone.Opened,
                    _ => BO.HowTheOrderIsDone.Opened
                };
            }

            return BO.HowTheOrderIsDone.InProgress;
        }
    }

    /// <summary>
    /// Deletes a courier if no deliveries are assigned (past or in progress).
    /// </summary>
    internal static void DeleteCourier(int courierId)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            // Check if courier has any deliveries (past or in progress)
            var courierDeliveries = s_dal.Delivery.ReadAll()
            .Where(d => d.CourierId == courierId);

            if (courierDeliveries.Any())
            {
                throw new BO.BlInvalidActionException(
                    $"Cannot delete courier {courierId}. Courier has delivery history or active deliveries.");
            }

            // If no deliveries exist, proceed with deletion
            try
            {
                s_dal.Courier.Delete(courierId);
            }
            catch (DO.DalDoesNotFoundException ex)
            {
                throw new BO.BlDoesNotExistException($"Courier with ID {courierId} does not exist", ex);
            }
            catch (Exception ex)
            {
                throw new BO.BlInvalidActionException($"Failed to delete courier with ID {courierId}: {ex.Message}", ex);
            }
        }
        Observers.NotifyItemUpdated(courierId); //stage 5
        Observers.NotifyListUpdated(); //stage 5
    }

    /// <summary>
    /// Adds a new courier after validating fields and encoding the password.
    /// </summary>
    internal static void AddNewCourier(BO.Courier courier)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            // Check if courier with same ID already exists
            var existingCourier = s_dal.Courier.ReadAll()
            .FirstOrDefault(c => c.Id == courier.Id);

            if (existingCourier != null)
            {
                throw new BO.BlAlreadyExistsException($"Courier with ID {courier.Id} already exists");
            }

            // Validate Israeli ID (must be 9 digits and pass checksum)
            if (!Tools.IsValidIsraeliId(courier.Id))
            {
                throw new BO.BlInvalidValueException($"Invalid Israeli ID: {courier.Id}");
            }

            // Validate Israeli phone number (starts with 0, exactly 10 digits)
            if (!Tools.IsValidIsraeliPhone(courier.Phone))
            {
                throw new BO.BlInvalidValueException($"Invalid Israeli phone number format: {courier.Phone}. Must start with 0 and contain exactly 10 digits");
            }

            // Validate email format
            if (!Tools.IsValidEmail(courier.Email))
            {
                throw new BO.BlInvalidValueException($"Invalid email format: {courier.Email}");
            }

            // Validate max distance
            if (courier.MaxDistance.HasValue)
            {
                if (courier.MaxDistance.Value < 0)
                {
                    throw new BO.BlInvalidValueException("Maximum distance cannot be negative");
                }

                var configMaxDistance = s_dal.Config.MaxAirDistanceKm;
                if (configMaxDistance.HasValue && courier.MaxDistance.Value > configMaxDistance.Value)
                {
                    throw new BO.BlInvalidValueException($"Maximum distance ({courier.MaxDistance.Value} km) exceeds system limit ({configMaxDistance.Value} km)");
                }
            }

            // Validate password presence and strength
            if (string.IsNullOrWhiteSpace(courier.Password))
            {
                throw new BO.BlInvalidValueException("Password is required");
            }
            if (!IsPasswordSecure(courier.Password))
            {
                throw new BO.BlInvalidValueException("Password must be at least 8 characters long and contain at least one uppercase letter, one lowercase letter, one digit, and one special character");
            }

            // Encode password before storing in DAL
            var encodedPassword = Tools.EncryptToBase64(courier.Password);

            // Map BO.Courier to DO.Courier
            var doCourier = new DO.Courier(
                Id: courier.Id,
                Password: encodedPassword,
                FullName: courier.Name,
                PhoneNumber: courier.Phone,
                Email: courier.Email,
                CourierType: (DO.VehicleType)courier.VehicleType,
                StartWorkTime: courier.StartWorkTime,
                MaxDistance: courier.MaxDistance,
                IsActive: courier.IsActive
            );

            // Add to database
            try
            {
                s_dal.Courier.Create(doCourier);
            }
            catch (DO.DalAlreadyExistsException ex)
            {
                throw new BO.BlAlreadyExistsException($"Courier with ID {courier.Id} already exists", ex);
            }
            catch (Exception ex)
            {
                throw new BO.BlInvalidActionException($"Failed to create courier: {ex.Message}", ex);
            }
        }
        Observers.NotifyListUpdated(); //stage5
    }

    /// <summary>
    /// Updates an existing courier's details.
    /// Manager and the courier themselves can update details, except IsActive status which is manager-only.
    /// Password can be updated separately via UpdatePassword method.
    /// </summary>
    internal static void UpdateCourier(int requesterId, int courierId, BO.Courier courier)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            // Verify courier exists
            var existingCourier = s_dal.Courier.ReadAll()
            .FirstOrDefault(c => c.Id == courierId);

            if (existingCourier == null)
            {
                throw new BO.BlDoesNotExistException($"Courier with ID {courierId} does not exist");
            }

            // Verify the courier object's ID matches the target ID
            if (courier.Id != courierId)
            {
                throw new BO.BlInvalidValueException($"Cannot change courier ID from {courierId} to {courier.Id}");
            }

            // Check authorization and restricted fields
            bool isManager = requesterId == s_dal.Config.ManagerId;
            bool isCourier = requesterId == courierId;

            if (!isManager && !isCourier)
            {
                throw new BO.BlInvalidActionException("Only the courier themselves or a manager can update courier details");
            }

            // Couriers cannot modify their own IsActive status
            if (isCourier && !isManager && courier.IsActive != existingCourier.IsActive)
            {
                throw new BO.BlInvalidActionException("Couriers cannot modify their own IsActive status");
            }

            // Validate phone number
            if (!Tools.IsValidIsraeliPhone(courier.Phone))
            {
                throw new BO.BlInvalidValueException($"Invalid Israeli phone number format: {courier.Phone}. Must start with 0 and contain exactly 10 digits");
            }

            // Validate email format
            if (!Tools.IsValidEmail(courier.Email))
            {
                throw new BO.BlInvalidValueException($"Invalid email format: {courier.Email}");
            }

            // Validate max distance
            if (courier.MaxDistance.HasValue)
            {
                if (courier.MaxDistance.Value < 0)
                {
                    throw new BO.BlInvalidValueException("Maximum distance cannot be negative");
                }

                var configMaxDistance = s_dal.Config.MaxAirDistanceKm;
                if (configMaxDistance.HasValue && courier.MaxDistance.Value > configMaxDistance.Value)
                {
                    throw new BO.BlInvalidValueException($"Maximum distance ({courier.MaxDistance.Value} km) exceeds system limit ({configMaxDistance.Value} km)");
                }
            }

            // Determine encoded password: if incoming password is empty/null, keep existing encoded password
            string encodedPassword;
            if (string.IsNullOrEmpty(courier.Password))
            {
                // Preserve existing encoded password from DAL
                encodedPassword = existingCourier.Password;
            }
            else
            {
                // If updating password, validate strength
                if (!IsPasswordSecure(courier.Password))
                    throw new BO.BlInvalidValueException("Password must be at least 8 characters long and contain at least one uppercase letter, one lowercase letter, one digit, and one special character");

                encodedPassword = Tools.EncryptToBase64(courier.Password);
            }

            // Map BO.Courier to DO.Courier, preserving restricted fields
            var updatedCourier = new DO.Courier(
                Id: existingCourier.Id, // Preserve original ID
                Password: encodedPassword,
                FullName: courier.Name,
                PhoneNumber: courier.Phone,
                Email: courier.Email,
                CourierType: (DO.VehicleType)courier.VehicleType,
                StartWorkTime: existingCourier.StartWorkTime, // Preserve original StartWorkTime
                MaxDistance: courier.MaxDistance,
                IsActive: courier.IsActive
            );

            // Update in database
            try
            {
                s_dal.Courier.Update(updatedCourier);
            }
            catch (DO.DalDoesNotFoundException ex)
            {
                throw new BO.BlDoesNotExistException($"Courier with ID {courierId} does not exist", ex);
            }
            catch (Exception ex)
            {
                throw new BO.BlInvalidActionException($"Failed to update courier with ID {courierId}: {ex.Message}", ex);
            }
        }
        Observers.NotifyItemUpdated(courierId); //stage5
    }

    /// <summary>
    /// Updates the password for a courier.
    /// Existing password is not required for update.
    /// </summary>
    internal static void UpdatePassword(int courierId, string password)
    {
        // Validate password input
        if (string.IsNullOrEmpty(password))
        {
            throw new BO.BlInvalidValueException("Password cannot be null or empty");
        }

        // Validate password security requirements
        if (!IsPasswordSecure(password))
        {
            throw new BO.BlInvalidValueException(
                "Password must be at least 8 characters long and contain at least one uppercase letter, " +
                "one lowercase letter, one digit, and one special character");
        }

        lock (AdminManager.BlMutex) //stage 7
        {
            // Retrieve existing courier
            var existingCourier = s_dal.Courier.ReadAll()
            .FirstOrDefault(c => c.Id == courierId);


            if (existingCourier == null)
            {
                throw new BO.BlDoesNotExistException($"Courier with ID {courierId} does not exist");
            }

            // Encode the new password
            var encodedPassword = Tools.EncryptToBase64(password);

            // Create updated courier with new password
            var updatedCourier = new DO.Courier(
                Id: existingCourier.Id,
                Password: encodedPassword,
                FullName: existingCourier.FullName,
                PhoneNumber: existingCourier.PhoneNumber,
                Email: existingCourier.Email,
                CourierType: existingCourier.CourierType,
                StartWorkTime: existingCourier.StartWorkTime,
                MaxDistance: existingCourier.MaxDistance,
                IsActive: existingCourier.IsActive
            );

            // Update in database
            try
            {
                s_dal.Courier.Update(updatedCourier);
            }
            catch (DO.DalDoesNotFoundException ex)
            {
                throw new BO.BlDoesNotExistException($"Courier with ID {courierId} does not exist", ex);
            }
            catch (Exception ex)
            {
                throw new BO.BlInvalidActionException($"Failed to update password for courier with ID {courierId}: {ex.Message}", ex);
            }
        }
        Observers.NotifyItemUpdated(courierId); //stage5
    }

    /// <summary>
    /// Periodic maintenance job: deactivates couriers that have no open deliveries and were inactive
    /// for longer than `Config.InactivityRange`.
    /// Uses `s_periodicMutex` to prevent overlap.
    /// </summary>
    internal static void DeactivateInactiveCouriers()
    {
        // If the previous periodic update is still in progress, exit immediately
        if (s_periodicMutex.CheckAndSetInProgress())
            return;

        List<int> updatedCourierIds = new();
        bool anyUpdated = false;

        try
        {
            List<DO.Courier> allCouriers;
            TimeSpan inactivityRange;
            DateTime currentTime;

            lock (AdminManager.BlMutex) //stage7
            {
                allCouriers = s_dal.Courier.ReadAll().ToList();
                inactivityRange = s_dal.Config.InactivityRange;
                currentTime = s_dal.Config.Clock;
            }

            foreach (var courier in allCouriers)
            {
                // Skip already inactive couriers
                if (!courier.IsActive)
                    continue;

                List<DO.Delivery> courierDeliveries;
                lock (AdminManager.BlMutex) //stage7
                {
                    courierDeliveries = s_dal.Delivery.ReadAll()
                        .Where(d => d.CourierId == courier.Id)
                        .OrderByDescending(d => d.EndDeliveryTime ?? d.StartDeliveryTime)
                        .ToList();
                }

                // Check if courier has an open delivery (currently working)
                var hasOpenDelivery = courierDeliveries.Any(d => !d.EndDeliveryTime.HasValue);
                if (hasOpenDelivery)
                    continue;

                // Determine the time to compare against
                DateTime lastActivityTime;
                var lastDelivery = courierDeliveries.FirstOrDefault();
                if (lastDelivery != null && lastDelivery.EndDeliveryTime.HasValue)
                    lastActivityTime = lastDelivery.EndDeliveryTime.Value;
                else
                    lastActivityTime = courier.StartWorkTime;

                // Calculate time since last activity
                var timeSinceLastActivity = currentTime - lastActivityTime;

                // If inactive period exceeded, deactivate the courier
                if (timeSinceLastActivity >= inactivityRange)
                {
                    var updatedCourier = new DO.Courier(
                        Id: courier.Id,
                        Password: courier.Password,
                        FullName: courier.FullName,
                        PhoneNumber: courier.PhoneNumber,
                        Email: courier.Email,
                        CourierType: courier.CourierType,
                        StartWorkTime: courier.StartWorkTime,
                        MaxDistance: courier.MaxDistance,
                        IsActive: false
                    );

                    lock (AdminManager.BlMutex) //stage7
                    {
                        try
                        {
                            s_dal.Courier.Update(updatedCourier);
                        }
                        catch (DO.DalDoesNotFoundException ex)
                        {
                            throw new BO.BlDoesNotExistException($"Courier with ID {courier.Id} does not exist", ex);
                        }
                        catch (Exception ex)
                        {
                            throw new BO.BlInvalidActionException($"Failed to deactivate courier with ID {courier.Id}: {ex.Message}", ex);
                        }
                    }

                    updatedCourierIds.Add(courier.Id);
                    anyUpdated = true;
                }
            }
        }
        finally
        {
            // release periodic mutex even if exception occurs
            s_periodicMutex.UnsetInProgress();
        }

        // Notifications must be outside lock
        foreach (var id in updatedCourierIds)
            Observers.NotifyItemUpdated(id); //stage5

        if (anyUpdated)
            Observers.NotifyListUpdated(); //stage5
    }

    /// <summary>
    /// Simulator job (Stage7): randomly assigns orders to couriers and completes/cancels deliveries.
    /// Uses `s_simulationMutex` to prevent overlap.
    /// </summary>
    internal static async Task SimulateCourierRoutineAsync() //stage7
    {
        // If the previous simulation is still in progress, exit immediately
        if (s_simulationMutex.CheckAndSetInProgress())
            return;

        List<int> updatedCourierIds = new();
        List<int> updatedOrderIds = new();
        bool listUpdated = false;

        try
        {
            // snapshot active couriers (materialize immediately)
            List<DO.Courier> activeCouriers;
            lock (AdminManager.BlMutex) //stage7
            {
                activeCouriers = s_dal.Courier.ReadAll()
                .Where(c => c.IsActive)
                .ToList();
            }

            foreach (var courier in activeCouriers)
            {
                // get current order-in-progress for this courier (DAL access inside method)
                BO.OrderInProgress? inProgress = GetOrderInProgress(courier.Id);

                if (inProgress is null)
                {
                    // courier has no order: with probability0.15 decide if he is even available
                    if (s_rand.NextDouble() >= 0.15)
                        continue;

                    // get possible open orders list for selection (heavy op) - done rarely
                    IEnumerable<BO.OpenOrderInList> openOrders = OrderManager.GetOpenOrdersForCourierSelection(
                    courier.Id,
                    onlyWithinPersonalMaxDistance: true);

                    var openOrdersList = openOrders.ToList();
                    if (openOrdersList.Count == 0)
                        continue;

                    // sometimes user opens list but doesn't choose
                    if (s_rand.NextDouble() >= 0.5)
                        continue;

                    // randomly choose order
                    var chosen = openOrdersList[s_rand.Next(openOrdersList.Count)];

                    try
                    {
                        // choose order for treatment according to existing business rules
                        OrderManager.ChooseOrderForTreatment(requesterId: s_dal.Config.ManagerId, courierId: courier.Id, orderId: chosen.OrderId);
                        updatedCourierIds.Add(courier.Id);
                        updatedOrderIds.Add(chosen.OrderId);
                        listUpdated = true;
                    }
                    catch
                    {
                        // ignore simulation failures (race conditions etc.)
                    }

                    continue;
                }

                // courier has an order in progress
                // decide if enough time passed based on estimated delivery time + random jitter
                DateTime now = AdminManager.Now;
                DateTime estimated = inProgress.EstimatedDeliveryTime;
                int extraMinutes = s_rand.Next(2, 16);
                bool enoughTimePassed = now >= estimated.AddMinutes(extraMinutes);

                if (enoughTimePassed)
                {
                    // finish delivery with varied end status
                    DO.OrderStatus status;
                    double roll = s_rand.NextDouble();
                    if (roll < 0.8)
                        status = DO.OrderStatus.Delivered;
                    else if (roll < 0.9)
                        status = DO.OrderStatus.RefusedByCustomer;
                    else
                        status = DO.OrderStatus.CustomerUnfound;

                    try
                    {
                        OrderManager.FinishDeliveryWithStatus(courier.Id, inProgress.DeliveryId, status);
                        updatedCourierIds.Add(courier.Id);
                        updatedOrderIds.Add(inProgress.OrderId);
                        listUpdated = true;
                    }
                    catch
                    {
                        // ignore simulation failures
                    }
                }
                else
                {
                    // not enough time: with small probability manager cancels handling
                    if (s_rand.NextDouble() < 0.1)
                    {
                        try
                        {
                            // existing rule in your BL: cancel order handling via CancelOrder (manager behavior)
                            OrderManager.CancelOrder(inProgress.OrderId, requesterId: s_dal.Config.ManagerId);
                            updatedCourierIds.Add(courier.Id);
                            updatedOrderIds.Add(inProgress.OrderId);
                            listUpdated = true;
                        }
                        catch
                        {
                            // ignore
                        }
                    }
                }
            }
        }
        finally
        {
            s_simulationMutex.UnsetInProgress();
        }

        // Notifications must be outside lock
        foreach (var id in updatedCourierIds.Distinct())
            Observers.NotifyItemUpdated(id);

        // Orders UI observers are managed by OrderManager, but Courier list may also need update.
        if (listUpdated)
            Observers.NotifyListUpdated();
    }

    /// <summary>
    /// Validates password strength:
    /// - At least 8 characters
    /// - Contains upper and lower case letters, digits, and special character
    /// </summary>
    internal static bool IsPasswordSecure(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            return false;
        }

        // Minimum length requirement
        if (password.Length < 8)
        {
            return false;
        }

        // Check for at least one uppercase letter
        if (!password.Any(char.IsUpper))
        {
            return false;
        }

        // Check for at least one lowercase letter
        if (!password.Any(char.IsLower))
        {
            return false;
        }

        // Check for at least one digit
        if (!password.Any(char.IsDigit))
        {
            return false;
        }

        // Check for at least one special character
        if (!password.Any(c => !char.IsLetterOrDigit(c)))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Encodes a password using reversible encryption for storage.
    /// </summary>
    internal static string EncodePassword(string password)
    {
        if (string.IsNullOrEmpty(password))
        {
            throw new BO.BlInvalidValueException("Password cannot be null or empty");
        }

        return Tools.EncryptToBase64(password);
    }

    /// <summary>
    /// Decodes a previously encoded password.
    /// </summary>
    internal static string DecodePassword(string encodedPassword)
    {
        if (string.IsNullOrEmpty(encodedPassword))
        {
            throw new BO.BlInvalidValueException("Encoded password cannot be null or empty");
        }

        return Tools.DecryptFromBase64(encodedPassword);
    }

    // NOTE: the simulation routine is implemented once above (Stage7). Avoid duplicate definitions.

}