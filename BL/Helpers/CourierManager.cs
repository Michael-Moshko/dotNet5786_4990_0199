using DalApi;
namespace Helpers;

internal static class CourierManager
{
    internal static ObserverManager Observers = new(); //stage5 
    private static IDal s_dal = Factory.Get; //stage4

    private static readonly AsyncMutex s_periodicMutex = new(); //stage7
    private static readonly Random s_rand = new(); //stage7
    private static readonly AsyncMutex s_simulationMutex = new(); //stage7

    internal static string GetUserType(int userId, string? userPassword)
    {
        // Validate input
        if (string.IsNullOrEmpty(userPassword))
            throw new BO.BlInvalidValueException("Password is required");

        lock (AdminManager.BlMutex) //stage 7
        {
            // Get all couriers from DAL
            var allCouriers = s_dal.Courier.ReadAll();

            // Check if the user is a courier
            var courier = allCouriers.FirstOrDefault(c => c.Id == userId);

            if (courier != null)
            {
                // Decode the stored password and compare
                // Decode stored password (supports both RSA-encrypted Base64 and plain text)
                var decodedPassword = DecodePassword(courier.Password);
                if (decodedPassword != userPassword)
                    throw new BO.BlInvalidValueException("Invalid credentials");

                return "Courier";
            }

            // Check if the user is a manager
            if (s_dal.Config.ManagerId == userId)
            {
                // Decode the stored manager password and compare
                var decodedManagerPassword = DecodePassword(s_dal.Config.ManagerPassword);
                if (decodedManagerPassword != userPassword)
                    throw new BO.BlInvalidValueException("Invalid credentials");

                return "Manager";
            }

            // Default case - not found
            throw new BO.BlDoesNotExistException("User not found or invalid credentials");
        }
    }
    
    internal static (int onTime, int late) GetDeliveryStats(int courierId)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            var allDeliveries = s_dal.Delivery.ReadAll();
            var maxSupplyRange = s_dal.Config.MaxSupplyRange;

            var courierDeliveries = allDeliveries
                .Where(d => d.CourierId == courierId &&
                           d.Status == DO.OrderStatus.Delivered);

            int deliveredOnTime = 0;
            int deliveredLate = 0;

            foreach (var delivery in courierDeliveries)
            {
                var duration = Tools.GetDeliveryDuration(delivery);

                if (duration <= maxSupplyRange)
                {
                    deliveredOnTime++;
                }
                else
                {
                    deliveredLate++;
                }
            }
            return (deliveredOnTime, deliveredLate);
        }
    }
    internal static BO.CourierInList CreateCourierInList(DO.Courier courier)
    {
        lock (AdminManager.BlMutex) //stage 7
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
                IdOfOrderInDelivery = s_dal.Delivery.ReadAll()
                                        .Where(d => d.CourierId == courier.Id && d.EndDeliveryTime == null)
                                        .Select(d => (int?)d.OrderId)
                                        .FirstOrDefault()
            };
        }
    }

    internal static IEnumerable<BO.CourierInList> CreateEnumerableForCourierInList()
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            var allCouriers = s_dal.Courier.ReadAll();
            return allCouriers.Select(c => CreateCourierInList(c));
        }
    }

    internal static BO.Courier CreateCourier(int CourierId)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            var courier = s_dal.Courier.ReadAll()
            .FirstOrDefault(d => d.Id == CourierId);

            if (courier == null)
            {
                throw new BO.BlDoesNotExistException($"Courier with ID {CourierId} does not exist");
            }

            // Decrypt password for presentation layer (keeps backward compatibility)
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

    internal static BO.OrderInProgress? GetOrderInProgress(int courierId)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            var deliveryInProgress = s_dal.Delivery.ReadAll()
            .FirstOrDefault(d => d.CourierId == courierId && d.EndDeliveryTime == null);
            if (deliveryInProgress == null)
            {
                return null;
            }
            var order = s_dal.Order.Read(deliveryInProgress.OrderId);
            var deliveryAirDistance = Tools.CalculateAirDistance(order.Latitude, order.Longitude, s_dal.Config.Latitude, s_dal.Config.Longitude);

            return new BO.OrderInProgress
            {
                OrderId = deliveryInProgress.OrderId,
                DeliveryId = deliveryInProgress.Id,
                OrderType = (BO.OrderType)order.OrderType,
                OrderDocumentation = order.Description,
                OrderAddress = order.Address,
                OrderWeight = order.Weight,
                IsOrderBreakable = order.IsBreakable,
                DeliveryAirDistance = Tools.CalculateAirDistance(order.Latitude, order.Longitude, s_dal.Config.Latitude, s_dal.Config.Longitude),
                DeliveryDistanceByCourier = deliveryInProgress.DelvieryDistance ?? 0.0,
                DeliverName = order.CustomerName,
                DeliverPhone = order.CustomerPhone,
                OrderOpenTime = order.OrderTime,
                StartDeliverTime = deliveryInProgress.StartDeliveryTime,
                EstimatedDeliveryTime = CalculateEstimatedDeliveryTime(
                    deliveryInProgress.StartDeliveryTime,
                    (BO.VehicleType)deliveryInProgress.shippingType,
                    deliveryAirDistance),
                LongestDeliveryTime = deliveryInProgress.StartDeliveryTime + s_dal.Config.MaxSupplyRange,
                OrderStatusNow = CalculateOrderStatus(deliveryInProgress.OrderId),
                ScheduleStatusNow = CalculateScheduleStatus(deliveryInProgress.StartDeliveryTime),
                HowManyTimeStays = CalculateTimeRemaining(deliveryInProgress.StartDeliveryTime)
            };
        }
    }

    internal static DateTime CalculateEstimatedDeliveryTime(DateTime startTime, BO.VehicleType vehicleType, double airDistance)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            var averageSpeedKmh = vehicleType switch
            {
                BO.VehicleType.Bike => s_dal.Config.BicycleAverageSpeedKmh,
                BO.VehicleType.Motorcycle => s_dal.Config.MotorcycleAverageSpeedKmh,
                BO.VehicleType.Car => s_dal.Config.CarAverageSpeedKmh,
                BO.VehicleType.Truck => s_dal.Config.TruckAverageSpeedKmh,
                _ => throw new BO.BlWrongEnumException($"Unknown vehicle type: {vehicleType}")
            };

            if (averageSpeedKmh <= 0)
            {
                throw new BO.BlInvalidValueException($"Invalid average speed configured for {vehicleType}");
            }

            var travelTimeHours = airDistance / averageSpeedKmh;
            var travelTime = TimeSpan.FromHours(travelTimeHours);

            return startTime.Add(travelTime);
        }
    }
    internal static TimeSpan CalculateTimeRemaining(DateTime startDeliveryTime)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            var currentTime = s_dal.Config.Clock;
            var maxSupplyRange = s_dal.Config.MaxSupplyRange;
            var deadline = startDeliveryTime.Add(maxSupplyRange);

            return deadline - currentTime;
        }
    }
    internal static BO.ScheduleStatus CalculateScheduleStatus(DateTime startDeliveryTime)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            var currentTime = s_dal.Config.Clock;
            var maxSupplyRange = s_dal.Config.MaxSupplyRange;
            var riskRange = s_dal.Config.RiskRange;

            // Calculate elapsed time since delivery started
            var timeElapsed = currentTime - startDeliveryTime;

            // Late: Exceeded maximum allowed delivery time
            if (timeElapsed > maxSupplyRange)
            {
                return BO.ScheduleStatus.Late;
            }

            // Calculate time remaining until deadline
            var timeRemaining = maxSupplyRange - timeElapsed;

            // InRisk: Within risk window before deadline
            if (timeRemaining <= riskRange)
            {
                return BO.ScheduleStatus.InRisk;
            }

            // OnTime: Still have comfortable time remaining
            return BO.ScheduleStatus.OnTime;
        }
    }

    internal static BO.ScheduleStatus CalculateScheduleStatusForDelivery(DO.Delivery? delivery)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            // Handle null delivery - treat as opened order with no delivery status yet
            if (delivery == null)
            {
                return BO.ScheduleStatus.OnTime; // Default for orders without deliveries
            }

            var maxSupplyRange = s_dal.Config.MaxSupplyRange;
            var riskRange = s_dal.Config.RiskRange;

            // For open deliveries (EndDeliveryTime is null)
            if (!delivery.EndDeliveryTime.HasValue)
            {
                var currentTime = s_dal.Config.Clock;
                var timeElapsed = currentTime - delivery.StartDeliveryTime;

                // Late: Exceeded maximum allowed delivery time
                if (timeElapsed > maxSupplyRange)
                {
                    return BO.ScheduleStatus.Late;
                }

                // Calculate time remaining until deadline
                var timeRemaining = maxSupplyRange - timeElapsed;

                // InRisk: Within risk window before deadline
                if (timeRemaining <= riskRange)
                {
                    return BO.ScheduleStatus.InRisk;
                }

                // OnTime: Still have comfortable time remaining
                return BO.ScheduleStatus.OnTime;
            }

            // For closed deliveries (EndDeliveryTime has value)
            var actualDuration = delivery.EndDeliveryTime.Value - delivery.StartDeliveryTime;

            // Check if delivered late
            if (actualDuration > maxSupplyRange)
            {
                return BO.ScheduleStatus.Late;
            }

            // Delivered on time with comfortable margin
            return BO.ScheduleStatus.OnTime;
        }
    }
    internal static BO.HowTheOrderIsDone CalculateOrderStatus(int orderId)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            // Get the delivery record for this order
            var delivery = s_dal.Delivery.ReadAll()
            .FirstOrDefault(d => d.OrderId == orderId);

            // If no delivery exists, order is still opened (not assigned to any courier)
            if (delivery == null)
            {
                return BO.HowTheOrderIsDone.Opened;
            }

            // If delivery has ended (EndDeliveryTime has value), check the final status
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

            // If delivery exists but hasn't ended (courier is actively delivering)
            return BO.HowTheOrderIsDone.InProgress;
        }
    }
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
    internal static string EncodePassword(string password)
    {
        if (string.IsNullOrEmpty(password))
        {
            throw new BO.BlInvalidValueException("Password cannot be null or empty");
        }

        // Reversible encryption for storage
        return Tools.EncryptToBase64(password);
    }

    internal static string DecodePassword(string encodedPassword)
    {
        if (string.IsNullOrEmpty(encodedPassword))
        {
            throw new BO.BlInvalidValueException("Encoded password cannot be null or empty");
        }

        return Tools.DecryptFromBase64(encodedPassword);
    }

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
                    if (s_rand.NextDouble() >=0.15)
                        continue;

                    // get possible open orders list for selection (heavy op) - done rarely
                    IEnumerable<BO.OpenOrderInList> openOrders = OrderManager.GetOpenOrdersForCourierSelection(
                    courier.Id,
                    onlyWithinPersonalMaxDistance: true);

                    var openOrdersList = openOrders.ToList();
                    if (openOrdersList.Count ==0)
                        continue;

                    // sometimes user opens list but doesn't choose
                    if (s_rand.NextDouble() >=0.5)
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
                int extraMinutes = s_rand.Next(2,16);
                bool enoughTimePassed = now >= estimated.AddMinutes(extraMinutes);

                if (enoughTimePassed)
                {
                    // finish delivery with varied end status
                    DO.OrderStatus status;
                    double roll = s_rand.NextDouble();
                    if (roll <0.8)
                        status = DO.OrderStatus.Delivered;
                    else if (roll <0.9)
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
                    if (s_rand.NextDouble() <0.1)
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

    // NOTE: IsBase64() is implemented inside Tools.

}

