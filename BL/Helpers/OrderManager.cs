using BlApi;
using BO;
using DalApi;
using DO;

namespace Helpers;

/// <summary>
/// Internal BL manager for order and delivery business logic.
///
/// Key design decisions:
/// - Order "status" is NOT stored on the order entity; it is derived from delivery history.
/// - Read/list operations MUST NOT call external services (geocoding/OSRM). Those are performed only on Add/Update.
/// - Uses `AdminManager.BlMutex` (Stage7) to serialize DAL access while simulator is running.
/// - Uses `Observers` (Stage5) to notify PL to refresh lists/details when deliveries/orders change.
/// </summary>
internal static class OrderManager
{
    internal static ObserverManager Observers = new(); //stage5
    private static IDal s_dal = DalApi.Factory.Get; //stage4

    /// <summary>
    /// Remaining time until order deadline (OrderTime + MaxSupplyRange), relative to the system clock (DAL clock).
    /// Returns zero for closed orders.
    /// </summary>
    private static TimeSpan CalculateTimeRemaining(int orderId)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            var order = s_dal.Order.Read(orderId);
            if (order is null)
                return TimeSpan.Zero;

            // Order status is derived from the most recent delivery.
            var lifecycle = CalculateOrderLifecycleStatus(orderId);

            // Closed orders: no remaining time is displayed.
            if (lifecycle is BO.OrderStatus.Delivered or BO.OrderStatus.RefusedByCustomer or BO.OrderStatus.Cancelled)
                return TimeSpan.Zero;

            // Business rule: deadline is based on order creation time + MaxSupplyRange.
            DateTime deadline = order.OrderTime.Add(s_dal.Config.MaxSupplyRange);

            // IMPORTANT: use the system clock (can be simulated), not DateTime.Now.
            DateTime now = s_dal.Config.Clock;

            // Clamp negative values to zero so UI won't show negative remaining time.
            var remaining = deadline - now;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }
    }

    /// <summary>
    /// Computes the user-facing lifecycle status of an order based on its delivery history.
    /// </summary>
    private static BO.OrderStatus CalculateOrderLifecycleStatus(int orderId)
    {
        // Lifecycle is derived from the most recent delivery attempt:
        // - No deliveries => Open
        // - Last delivery without EndDeliveryTime => InTreatment
        // - Otherwise => closed status, with a rule that certain failures reopen the order
        var deliveries = s_dal.Delivery
            .ReadAll(d => d.OrderId == orderId)
            .OrderBy(d => d.StartDeliveryTime)
            .ToList();

        var last = deliveries.LastOrDefault();

        if (last is null)
            return BO.OrderStatus.Open;

        if (last.EndDeliveryTime is null)
            return BO.OrderStatus.InTreatment;

        // Closed delivery attempt.
        return last.Status switch
        {
            DO.OrderStatus.Delivered => BO.OrderStatus.Delivered,
            DO.OrderStatus.RefusedByCustomer => BO.OrderStatus.RefusedByCustomer,
            DO.OrderStatus.Cancelled => BO.OrderStatus.Cancelled,

            // Business rule: these outcomes keep the order open for re-picking.
            DO.OrderStatus.CustomerUnfound => BO.OrderStatus.Open,
            DO.OrderStatus.DeliveryFailed => BO.OrderStatus.Open,
            _ => BO.OrderStatus.Open
        };
    }

    /// <summary>
    /// Returns full order details for the order screen.
    /// NOTE: this method must stay offline (no external geocoding/OSRM calls).
    /// </summary>
    internal static BO.Order GetOrderDetails(int orderId, int requesterId)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            DO.Order doOrder = s_dal.Order.Read(orderId)
                ?? throw new BO.BlDoesNotExistException($"Order with id={orderId} does not exist");

            // IMPORTANT: Do NOT call external geocoding APIs on read/list operations.
            // Coordinates are calculated only on AddOrder or when the order address changes.
            double latitude = doOrder.Latitude;
            double longitude = doOrder.Longitude;

            // The most recent delivery is used to compute schedule status.
            var lastDelivery = s_dal.Delivery.ReadAll(d => d.OrderId == orderId)
                .OrderBy(d => d.StartDeliveryTime)
                .LastOrDefault();

            return new BO.Order()
            {
                OrderId = doOrder.Id,
                OrderOpenTime = doOrder.OrderTime,
                Latitude = latitude,
                Longitude = longitude,
                Address = doOrder.Address,
                Description = doOrder.Description,
                OrderType = (BO.OrderType)doOrder.OrderType,
                CustomerPhone = doOrder.CustomerPhone,
                CustomerName = doOrder.CustomerName,
                IsBreakable = doOrder.IsBreakable,
                Weight = doOrder.Weight,

                // Haversine (air) distance from company to order.
                AirDistance = Tools.CalculateAirDistance(
                    doOrder.Latitude,
                    doOrder.Longitude,
                    s_dal.Config.Latitude ?? 0,
                    s_dal.Config.Longitude ?? 0),

                // Only relevant when an active delivery exists.
                EstimateDeliveryTime = CalculateEstimatedDeliveryTime(orderId),
                MaxDeliveryTime = CalculateMaxDeliveryTime(orderId),

                OrderStatus = CalculateOrderLifecycleStatus(orderId),

                // If no deliveries exist, default to OnTime.
                ScheduleStatus = lastDelivery != null
                    ? CourierManager.CalculateScheduleStatusForDelivery(lastDelivery)
                    : BO.ScheduleStatus.OnTime,

                // Remaining time until deadline (OrderTime + MaxSupplyRange).
                TimeLeft = CalculateTimeRemaining(orderId),

                // Delivery history list for this order.
                DeliveriesOfThisOrder = GetDeliveriesForOrder(orderId),
            };
        }
    }

    internal static void DeleteOrder(int orderId, int requesterId)
    {
        // Business decision: orders are not physically deleted (keeps history/auditability).
        throw new BO.BlInvalidActionException("Orders cannot be deleted from the system.");
    }

    internal static void AddOrder(BO.Order order, int requesterId)
        => AddOrderAsync(order, requesterId).GetAwaiter().GetResult();

    /// <summary>
    /// Adds a new order.
    /// This is the place where external calls are allowed:
    /// - geocoding to get coordinates
    /// - route distance caching (walk/drive) for offline future calculations
    /// </summary>
    internal static async Task AddOrderAsync(BO.Order order, int requesterId)
    {
        // Validate required fields and config-dependent constraints (no external calls).
        Tools.ValidateOrderForAddOrUpdate(order, s_dal);

        // Always geocode on add to ensure DAL coordinates match the address.
        var coordinates = await Tools.GetCoordinatesFromAddressAsync(order.Address).ConfigureAwait(false);

        if (coordinates is null)
        {
            throw new BO.BlInvalidValueException($"Could not geocode address: {order.Address}. Please verify the address is valid.");
        }

        // Pre-calc route distances once (nullable on failure) so later list/details logic can stay offline.
        double? walkKm = null;
        double? driveKm = null;
        if (s_dal.Config.Latitude is double companyLat && s_dal.Config.Longitude is double companyLon)
        {
            var route = await Tools.GetRouteDistancesAsync(companyLat, companyLon, coordinates.Value.Latitude, coordinates.Value.Longitude)
                .ConfigureAwait(false);
            walkKm = route?.WalkDistance;
            driveKm = route?.DriveDistance;
        }

        DO.Order doOrder = new()
        {
            Id = 0, //0 => auto-generated by DAL
            OrderTime = order.OrderOpenTime,
            Latitude = coordinates.Value.Latitude, // Persist API coordinates
            Longitude = coordinates.Value.Longitude,
            Address = order.Address,
            Description = order.Description,
            OrderType = (DO.OrderType)order.OrderType,
            CustomerPhone = order.CustomerPhone,
            CustomerName = order.CustomerName,
            IsBreakable = order.IsBreakable,
            Weight = order.Weight,
            WalkDistanceKm = walkKm,
            DriveDistanceKm = driveKm
        };

        try
        {
            lock (AdminManager.BlMutex) //stage7
                s_dal.Order.Create(doOrder);
        }
        catch (DO.DalAlreadyExistsException ex)
        {
            // Wrap DAL exception as BL exception.
            throw new BO.BlAlreadyExistsException($"Order with ID {order.OrderId} already exists", ex);
        }
        catch (Exception ex)
        {
            throw new BO.BlInvalidActionException($"Failed to create order: {ex.Message}", ex);
        }

        // Notify list observers so order lists refresh.
        Observers.NotifyListUpdated();
    }

    /// <summary>
    /// Assigns an order to a courier by creating a new delivery attempt.
    /// </summary>
    internal static void ChooseOrderForTreatment(int requesterId, int courierId, int orderId)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            // Validate order exists.
            _ = s_dal.Order.Read(orderId)
                   ?? throw new BO.BlDoesNotExistException($"Order with id={orderId} does not exist");

            // Validate courier exists.
            var courier = s_dal.Courier.ReadAll()
                         .FirstOrDefault(c => c.Id == courierId)
                         ?? throw new BO.BlDoesNotExistException($"Courier with id={courierId} does not exist");

            // Validate pickable state using derived lifecycle.
            var lifecycle = CalculateOrderLifecycleStatus(orderId);
            if (lifecycle == BO.OrderStatus.InTreatment)
                throw new BO.BlInvalidActionException($"Order with id={orderId} is already in treatment and cannot be selected");

            if (lifecycle is BO.OrderStatus.Delivered or BO.OrderStatus.Cancelled or BO.OrderStatus.RefusedByCustomer)
                throw new BO.BlInvalidActionException($"Order with id={orderId} is already closed and cannot be selected for treatment");

            // Use system time (DAL clock).
            DateTime now = AdminManager.Now;

            // Use cached walk/drive distance when available; selection flow does not call external OSRM.
            double? actualDistance = CalculateActualRouteDistance(courierId, orderId);

            var newDelivery = new DO.Delivery(
                Id: 0,
                OrderId: orderId,
                CourierId: courierId,
                shippingType: (DO.VehicleType)courier.CourierType,
                StartDeliveryTime: now,
                EndDeliveryTime: null,
                DelvieryDistance: actualDistance,
                Status: null);

            try
            {
                s_dal.Delivery.Create(newDelivery);
            }
            catch (DO.DalAlreadyExistsException ex)
            {
                throw new BO.BlAlreadyExistsException($"Delivery for order {orderId} already exists", ex);
            }
            catch (Exception ex)
            {
                throw new BO.BlInvalidActionException($"Failed to create delivery for order {orderId}: {ex.Message}", ex);
            }
        }

        // Notify observers so pick/order lists refresh and the selected order disappears.
        Observers.NotifyListUpdated();
        Observers.NotifyItemUpdated(orderId);
    }

    private static DateTime? CalculateEstimatedDeliveryTime(int orderId)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            // Get all deliveries for this order
            var deliveries = s_dal.Delivery
            .ReadAll(d => d.OrderId == orderId)
            .OrderBy(d => d.StartDeliveryTime)
            .ToList();

            // Get the last delivery (most recent)
            var activeDelivery = deliveries.LastOrDefault();

            // If no delivery exists or delivery has ended, return null
            if (activeDelivery is null || activeDelivery.EndDeliveryTime is not null)
                return null;

            // Get the order details to calculate distance
            var order = s_dal.Order.Read(orderId);
            if (order is null)
                return null;

            // Calculate air distance from company to delivery location
            double airDistanceKm = Tools.CalculateAirDistance(
                s_dal.Config.Latitude ?? 0,
                s_dal.Config.Longitude ?? 0,
                order.Latitude,
                order.Longitude);

            // Get average speed based on vehicle type
            double averageSpeedKmh = activeDelivery.shippingType switch
            {
                DO.VehicleType.Car => s_dal.Config.CarAverageSpeedKmh,
                DO.VehicleType.Motorcycle => s_dal.Config.MotorcycleAverageSpeedKmh,
                DO.VehicleType.Bike => s_dal.Config.BicycleAverageSpeedKmh,
                DO.VehicleType.Truck => s_dal.Config.TruckAverageSpeedKmh,
                _ => s_dal.Config.BicycleAverageSpeedKmh
            };

            // Calculate estimated time in hours
            double estimatedHours = airDistanceKm / averageSpeedKmh;

            // Add estimated time to delivery start time
            DateTime estimatedDeliveryTime = activeDelivery.StartDeliveryTime.AddHours(estimatedHours);

            return estimatedDeliveryTime;
        }
    }

    private static DateTime? CalculateMaxDeliveryTime(int orderId)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            // Get all deliveries for this order
            var deliveries = s_dal.Delivery
            .ReadAll(d => d.OrderId == orderId)
            .OrderBy(d => d.StartDeliveryTime)
            .ToList();

            // Get the last delivery (most recent)
            var activeDelivery = deliveries.LastOrDefault();

            // If no delivery exists or delivery has ended, return null
            if (activeDelivery is null || activeDelivery.EndDeliveryTime is not null)
                return null;

            // Calculate max delivery time based on start time + configured max supply range
            DateTime maxDeliveryTime = activeDelivery.StartDeliveryTime.Add(s_dal.Config.MaxSupplyRange);

            return maxDeliveryTime;
        }
    }

    private static List<BO.DeliveryPerOrderInList> GetDeliveriesForOrder(int orderId)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            return s_dal.Delivery
            .ReadAll(d => d.OrderId == orderId)
            .OrderBy(d => d.StartDeliveryTime)
            .Select(delivery => new BO.DeliveryPerOrderInList
            {
                DeliveryId = delivery.Id,
                CourierId = delivery.CourierId,
                CourierName = s_dal.Courier.ReadAll()
                    .FirstOrDefault(c => c.Id == delivery.CourierId)?.FullName,
                DeliveryType = (BO.VehicleType)delivery.shippingType,
                StartDeliverTime = delivery.StartDeliveryTime,
                EndOrderStatus = (BO.DeliveryEndStatus?)delivery.Status,
                EndDeliverTime = delivery.EndDeliveryTime
            })
            .ToList();
        }
    }

    internal static int[] GetOrderSummary()
    {
        // Array size:5 OrderStatus values ×3 ScheduleStatus values =15
        int[] summary = new int[15];

        lock (AdminManager.BlMutex) //stage7
        {
            // Get all orders
            var allOrders = s_dal.Order.ReadAll();

            foreach (var order in allOrders)
            {
                var orderStatus = CalculateOrderLifecycleStatus(order.Id);
                var scheduleStatus = CalculateScheduleStatusForOrderList(order.Id);

                int orderStatusIndex = (int)orderStatus;
                int scheduleStatusIndex = (int)scheduleStatus;
                int arrayIndex = (orderStatusIndex * 3) + scheduleStatusIndex;

                if (arrayIndex >= 0 && arrayIndex < summary.Length)
                    summary[arrayIndex]++;
            }

            return summary;
        }
    }

    private static BO.ScheduleStatus CalculateScheduleStatusForOrderList(int orderId)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            var order = s_dal.Order.Read(orderId);
            if (order is null)
                return BO.ScheduleStatus.OnTime;

            var deliveries = s_dal.Delivery
                .ReadAll(d => d.OrderId == orderId)
                .OrderBy(d => d.StartDeliveryTime)
                .ToList();

            var last = deliveries.LastOrDefault();
            var lifecycle = CalculateOrderLifecycleStatus(orderId);

            DateTime deadline = order.OrderTime.Add(s_dal.Config.MaxSupplyRange);
            DateTime now = s_dal.Config.Clock;

            // CLOSED: status is about whether the order met the deadline.
            // If delivery exists, use its end time; otherwise treat as on time.
            if (lifecycle is BO.OrderStatus.Delivered or BO.OrderStatus.RefusedByCustomer or BO.OrderStatus.Cancelled)
            {
                var end = last?.EndDeliveryTime;
                if (end is null)
                    return BO.ScheduleStatus.OnTime;

                return end.Value > deadline ? BO.ScheduleStatus.Late : BO.ScheduleStatus.OnTime;
            }

            // OPEN / IN TREATMENT: determine if it's late already, otherwise whether it's in risk.
            if (now > deadline)
                return BO.ScheduleStatus.Late;

            var timeLeft = deadline - now;

            // Estimate travel time for *this* order:
            // - If order is currently in treatment => we know the courier type from the active delivery
            // - If order is open (no active delivery) => use the cached walk/drive distance and assume fastest realistic option:
            // treat DriveDistance as the relevant one when available, otherwise WalkDistance.
            TimeSpan estTravel = TimeSpan.Zero;

            // In treatment: estimate remaining based on active courier vehicle + cached distance; fallback to air distance.
            if (lifecycle == BO.OrderStatus.InTreatment && last is not null && last.EndDeliveryTime is null)
            {
                estTravel = EstimateDurationForVehicle(last.shippingType, order) ?? TimeSpan.Zero;
            }
            else
            {
                // Open: estimate as walking if only walk distance exists; otherwise driving.
                // (This keeps it simple and matches "walk distance => walk risk time, else vehicle calc".)
                var useVehicle = order.DriveDistanceKm.HasValue ? DO.VehicleType.Car : DO.VehicleType.Bike;
                estTravel = EstimateDurationForVehicle(useVehicle, order) ?? TimeSpan.Zero;
            }

            // Risk rule:
            // OnTime: enough buffer beyond risk zone.
            // InRisk: remaining time is within (estimated travel + RiskRange).
            // Late already handled above.
            var riskThreshold = estTravel + s_dal.Config.RiskRange;
            return timeLeft <= riskThreshold ? BO.ScheduleStatus.InRisk : BO.ScheduleStatus.OnTime;
        }
    }

    private static TimeSpan? EstimateDurationForVehicle(DO.VehicleType vehicleType, DO.Order order)
    {
        // prefer cached route distance by "walking" vs "driving"
        double? distanceKm = vehicleType == DO.VehicleType.Bike
            ? order.WalkDistanceKm
            : order.DriveDistanceKm;

        // fallback to air distance (no OSRM calls here)
        if (!distanceKm.HasValue || distanceKm.Value <= 0)
        {
            try
            {
                distanceKm = Tools.CalculateAirDistance(order.Latitude, order.Longitude, s_dal.Config.Latitude, s_dal.Config.Longitude);
            }
            catch
            {
                return null;
            }
        }

        double speedKmh = vehicleType switch
        {
            DO.VehicleType.Car => s_dal.Config.CarAverageSpeedKmh,
            DO.VehicleType.Motorcycle => s_dal.Config.MotorcycleAverageSpeedKmh,
            DO.VehicleType.Bike => s_dal.Config.BicycleAverageSpeedKmh,
            DO.VehicleType.Truck => s_dal.Config.TruckAverageSpeedKmh,
            _ => s_dal.Config.BicycleAverageSpeedKmh
        };

        if (speedKmh <= 0)
            return null;

        return TimeSpan.FromHours(distanceKm.Value / speedKmh);
    }

    internal static IEnumerable<BO.OrderInList> GetAllOrdersList()
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            // Read all orders from DAL
            var allOrders = s_dal.Order.ReadAll();

            // Convert to OrderInList using the existing helper method
            return ConvertToOrderInList(allOrders);
        }
    }

    private static IEnumerable<BO.OrderInList> ConvertToOrderInList(IEnumerable<DO.Order> orders)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            return orders.Select(order =>
            {
                var deliveries = s_dal.Delivery
                    .ReadAll(d => d.OrderId == order.Id)
                    .OrderBy(d => d.StartDeliveryTime)
                    .ToList();

                var lastDelivery = deliveries.LastOrDefault();

                return new BO.OrderInList
                {
                    OrderId = order.Id,
                    DeliveryId = lastDelivery?.Id,
                    OrderType = (BO.OrderType)order.OrderType,
                    OrderStatus = CalculateOrderLifecycleStatus(order.Id),
                    ScheduleStatus = CalculateScheduleStatusForOrderList(order.Id),
                    TimeLeft = CalculateTimeRemaining(order.Id),
                    AirDistance = Tools.CalculateAirDistance(
                        order.Latitude,
                        order.Longitude,
                        s_dal.Config.Latitude ?? 0,
                        s_dal.Config.Longitude ?? 0),
                    CompletionTime = CalculateCompletionTime(order.Id),
                    NumberOfOrders = s_dal.Delivery.ReadAll(d => d.OrderId == order.Id).Count()
                };
            });
        }
    }

    internal static void UpdateOrderDetails(BO.Order order, int requesterId)
        => UpdateOrderDetailsAsync(order, requesterId).GetAwaiter().GetResult();

    internal static async Task UpdateOrderDetailsAsync(BO.Order order, int requesterId)
    {
        // Validate required fields and config-dependent constraints (no external calls).
        Tools.ValidateOrderForAddOrUpdate(order, s_dal);

        // Step1: Validate that the order exists       
        var existingOrder = s_dal.Order.Read(order.OrderId)
        ?? throw new BO.BlDoesNotExistException($"Order with id={order.OrderId} does not exist");

        // Step2: Check if requester is a courier (couriers are not allowed to update orders)
        var isCourier = s_dal.Courier.ReadAll().Any(c => c.Id == requesterId);
        if (isCourier)
            throw new BO.BlInvalidActionException($"Courier with id={requesterId} is not authorized to update orders");

        // Step3: Validate requester is the manager
        if (requesterId != s_dal.Config.ManagerId)
            throw new BO.BlInvalidActionException($"User with id={requesterId} is not authorized to update orders. Only the manager can update orders.");

        // Step4: Validate that immutable fields have not been changed
        if (order.OrderId != existingOrder.Id)
            throw new BO.BlInvalidActionException($"Order ID cannot be changed. Original: {existingOrder.Id}, Attempted: {order.OrderId}");

        if (order.OrderOpenTime != existingOrder.OrderTime)
            throw new BO.BlInvalidActionException($"Order time cannot be changed. Original: {existingOrder.OrderTime}, Attempted: {order.OrderOpenTime}");

        // Step5: CHECK IF ADDRESS CHANGED - if so, recalculate coordinates
        bool addressChanged = !string.Equals(existingOrder.Address, order.Address, StringComparison.OrdinalIgnoreCase);

        double latitude = existingOrder.Latitude;
        double longitude = existingOrder.Longitude;
        double? walkKm = existingOrder.WalkDistanceKm;
        double? driveKm = existingOrder.DriveDistanceKm;

        if (addressChanged)
        {
            var coordinates = await Tools.GetCoordinatesFromAddressAsync(order.Address).ConfigureAwait(false);
            if (coordinates is null)
                throw new BO.BlInvalidValueException($"Could not geocode new address: {order.Address}. Please verify the address is valid.");

            latitude = coordinates.Value.Latitude;
            longitude = coordinates.Value.Longitude;

            walkKm = null;
            driveKm = null;
            if (s_dal.Config.Latitude is double companyLat && s_dal.Config.Longitude is double companyLon)
            {
                var route = await Tools.GetRouteDistancesAsync(companyLat, companyLon, latitude, longitude).ConfigureAwait(false);
                walkKm = route?.WalkDistance;
                driveKm = route?.DriveDistance;
            }
        }

        var updatedOrder = new DO.Order(
            Id: existingOrder.Id,
            OrderTime: existingOrder.OrderTime,
            Latitude: latitude,
            Longitude: longitude,
            Address: order.Address,
            Description: order.Description,
            OrderType: (DO.OrderType)order.OrderType,
            CustomerPhone: order.CustomerPhone,
            CustomerName: order.CustomerName,
            IsBreakable: order.IsBreakable,
            Weight: order.Weight,
            WalkDistanceKm: walkKm,
            DriveDistanceKm: driveKm
        );

        try
        {
            lock (AdminManager.BlMutex) //stage 7          
                s_dal.Order.Update(updatedOrder);
        }
        catch (DO.DalDoesNotFoundException ex)
        {
            throw new BO.BlDoesNotExistException($"Order with ID {order.OrderId} does not exist", ex);
        }
        catch (Exception ex)
        {
            throw new BO.BlInvalidActionException($"Failed to update order with ID {order.OrderId}: {ex.Message}", ex);
        }
        Observers.NotifyItemUpdated(order.OrderId); //stage 5
        Observers.NotifyListUpdated(); //stage 5
    }

    internal static void CancelOrder(int orderId, int requesterId)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            // Validate order exists
            _ = s_dal.Order.Read(orderId)
             ?? throw new BO.BlDoesNotExistException($"Order with id={orderId} does not exist");

            // Use lifecycle status (business meaning) instead of "any closed delivery exists"
            var lifecycle = CalculateOrderLifecycleStatus(orderId);
            if (lifecycle is not (BO.OrderStatus.Open or BO.OrderStatus.InTreatment))
                throw new BO.BlInvalidActionException($"Order with id={orderId} cannot be cancelled when status is {lifecycle}");

            DateTime now = AdminManager.Now;

            if (lifecycle == BO.OrderStatus.InTreatment)
            {
                // Cancel in processing: close the active (last) delivery.
                var activeDelivery = s_dal.Delivery
                .ReadAll(d => d.OrderId == orderId)
                .OrderBy(d => d.StartDeliveryTime)
                .LastOrDefault(d => d.EndDeliveryTime is null)
                 ?? throw new BO.BlInvalidActionException($"Order with id={orderId} is not currently in treatment.");

                // Ensure we persist some distance for history
                double? distance = activeDelivery.DelvieryDistance;
                if (!distance.HasValue || distance.Value <= 0)
                {
                    var order = s_dal.Order.Read(orderId);
                    if (order is not null)
                    {
                        // Prefer cached route distance by vehicle type
                        if (activeDelivery.shippingType == DO.VehicleType.Bike)
                            distance = order.WalkDistanceKm;
                        else
                            distance = order.DriveDistanceKm;

                        // Fallback to air distance (no OSRM call)
                        if (!distance.HasValue || distance.Value <= 0)
                        {
                            try
                            {
                                distance = Tools.CalculateAirDistance(
                                order.Latitude,
                                order.Longitude,
                                s_dal.Config.Latitude,
                                s_dal.Config.Longitude);
                            }
                            catch
                            {
                                distance = 0;
                            }
                        }
                    }
                }

                // Ensure non-zero duration for history (avoid equal start/end)
                var endTime = now;
                if (endTime <= activeDelivery.StartDeliveryTime)
                    endTime = activeDelivery.StartDeliveryTime.AddMinutes(1);

                var updatedDelivery = activeDelivery with
                {
                    EndDeliveryTime = endTime,
                    DelvieryDistance = distance,
                    Status = DO.OrderStatus.Cancelled
                };

                s_dal.Delivery.Update(updatedDelivery);
            }
            else
            {
                // Cancel open: add a dummy cancellation delivery (start=end=now)
                // Persist a meaningful distance when possible (no OSRM call here)
                double? distance = 0;
                var order = s_dal.Order.Read(orderId);
                if (order is not null)
                {
                    // no courier assigned -> assume bike as historical default
                    distance = order.WalkDistanceKm;

                    if (!distance.HasValue || distance.Value <= 0)
                    {
                        try
                        {
                            distance = Tools.CalculateAirDistance(
                            order.Latitude,
                            order.Longitude,
                            s_dal.Config.Latitude,
                            s_dal.Config.Longitude);
                        }
                        catch
                        {
                            distance = 0;
                        }
                    }
                }

                // Ensure non-zero duration for history
                var endTime = now;
                if (endTime <= now)
                    endTime = now.AddMinutes(1);

                var cancelledDelivery = new DO.Delivery(
                Id: 0,
                OrderId: orderId,
                CourierId: 0,
                shippingType: DO.VehicleType.Bike,
                StartDeliveryTime: now,
                EndDeliveryTime: endTime,
                DelvieryDistance: distance,
                Status: DO.OrderStatus.Cancelled);

                s_dal.Delivery.Create(cancelledDelivery);
            }
        }

        // Notifications outside lock
        Observers.NotifyItemUpdated(orderId);
        Observers.NotifyListUpdated();
    }

    internal static void CompleteDelivery(int courierId, int deliveryId)
    {
        // Step1: Validate that the delivery exists
        var delivery = s_dal.Delivery.ReadAll()
        .FirstOrDefault(d => d.Id == deliveryId)
        ?? throw new BO.BlDoesNotExistException($"Delivery with id={deliveryId} does not exist");


        // Step2: Validate that the courier is assigned to this delivery
        if (delivery.CourierId != courierId)
            throw new BO.BlInvalidActionException($"Courier with id={courierId} is not assigned to delivery with id={deliveryId}");

        // Step3: Validate that the delivery is not already completed
        if (delivery.EndDeliveryTime is not null)
            throw new BO.BlInvalidActionException($"Delivery with id={deliveryId} is already completed");

        // Step4: Get current system time
        DateTime now = AdminManager.Now;

        // Ensure non-zero duration for history
        var endTime = now;
        if (endTime <= delivery.StartDeliveryTime)
            endTime = delivery.StartDeliveryTime.AddMinutes(1);

        // Ensure we persist some distance for history
        double? distance = delivery.DelvieryDistance;
        if (!distance.HasValue || distance.Value <= 0)
        {
            var order = s_dal.Order.Read(delivery.OrderId);
            if (order is not null)
            {
                if (delivery.shippingType == DO.VehicleType.Bike)
                    distance = order.WalkDistanceKm;
                else
                    distance = order.DriveDistanceKm;

                if (!distance.HasValue || distance.Value <= 0)
                {
                    try
                    {
                        distance = Tools.CalculateAirDistance(
                        order.Latitude,
                        order.Longitude,
                        s_dal.Config.Latitude,
                        s_dal.Config.Longitude);
                    }
                    catch
                    {
                        distance = 0;
                    }
                }
            }
        }

        // Step6: Update the delivery with end time, status, and distance
        var updatedDelivery = delivery with
        {
            EndDeliveryTime = endTime,
            Status = DO.OrderStatus.Delivered,
            DelvieryDistance = distance
        };

        // Step7: Update the delivery in the data layer
        try
        {
            s_dal.Delivery.Update(updatedDelivery);
        }
        catch (DO.DalDoesNotFoundException ex)
        {
            throw new BO.BlDoesNotExistException($"Delivery with ID {deliveryId} does not exist", ex);
        }
        catch (Exception ex)
        {
            throw new BO.BlInvalidActionException($"Failed to complete delivery with ID {deliveryId}: {ex.Message}", ex);
        }

        Observers.NotifyItemUpdated(updatedDelivery.Id); //stage 5
    }
    internal static IEnumerable<BO.ClosedDeliveryInList> GetClosedDeliveriesForCourier(int courierId)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            // Get all closed deliveries for this courier (where EndDeliveryTime is not null)
            var closedDeliveries = s_dal.Delivery
            .ReadAll(d => d.CourierId == courierId && d.EndDeliveryTime != null)
            .OrderByDescending(d => d.EndDeliveryTime);

            // Convert each delivery to ClosedDeliveryInList
            return closedDeliveries.Select(delivery =>
            {
                // Get the associated order
                var order = s_dal.Order.Read(delivery.OrderId);

                // Defensive: closed list should always have an end time, but keep UI stable if data is inconsistent
                var end = delivery.EndDeliveryTime ?? delivery.StartDeliveryTime;
                var duration = end - delivery.StartDeliveryTime;
                if (duration < TimeSpan.Zero)
                    duration = TimeSpan.Zero;

                return new BO.ClosedDeliveryInList
                {
                    DeliveryId = delivery.Id,
                    OrderId = delivery.OrderId,
                    OrderType = order != null ? (BO.OrderType)order.OrderType : BO.OrderType.Pots,
                    OrderAddress = order?.Address ?? string.Empty,
                    DeliveryTotalTime = duration,
                    OrderEndStatus = (BO.DeliveryEndStatus)delivery.Status.GetValueOrDefault(),
                    CourierType = (BO.VehicleType)delivery.shippingType,
                    // Actual distance saved on the delivery record (not air distance)
                    DeliveryDistanceByCourier = delivery.DelvieryDistance ?? 0.0
                };
            });
        }
    }
    private static double? CalculateActualRouteDistance(int courierId, int orderId)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            // Step1: Get courier details to determine vehicle type
            var courier = s_dal.Courier.ReadAll()
            .FirstOrDefault(c => c.Id == courierId);

            if (courier is null)
                return null;

            // Step2: Get order details to retrieve delivery coordinates
            var order = s_dal.Order.Read(orderId);

            if (order is null)
                return null;

            // Prefer cached distances if available (avoid API call)
            if (courier.CourierType == DO.VehicleType.Bike && order.WalkDistanceKm.HasValue)
                return order.WalkDistanceKm.Value;
            if (courier.CourierType != DO.VehicleType.Bike && order.DriveDistanceKm.HasValue)
                return order.DriveDistanceKm.Value;

            // Per project requirement: do not call OSRM on selection/list flows.
            // If distances were not cached during Add/Update, keep as null.
            return null;
        }
    }

    private static TimeSpan? CalculateActualDeliveryTime(int courierId, int orderId)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            // Step 1: Get actual route distance
            double? routeDistance = CalculateActualRouteDistance(courierId, orderId);

            if (routeDistance is null)
                return null;

            // Step 2: Get courier details to determine vehicle type
            var courier = s_dal.Courier.ReadAll()
                .FirstOrDefault(c => c.Id == courierId);

            if (courier is null)
                return null;

            // Step 3: Get average speed based on vehicle type
            double averageSpeedKmh = courier.CourierType switch
            {
                DO.VehicleType.Car => s_dal.Config.CarAverageSpeedKmh,
                DO.VehicleType.Motorcycle => s_dal.Config.MotorcycleAverageSpeedKmh,
                DO.VehicleType.Bike => s_dal.Config.BicycleAverageSpeedKmh,
                DO.VehicleType.Truck => s_dal.Config.TruckAverageSpeedKmh,
                _ => s_dal.Config.BicycleAverageSpeedKmh
            };

            // Step 4: Calculate time in hours
            double estimatedHours = routeDistance.Value / averageSpeedKmh;

            // Step 5: Convert to TimeSpan and return
            return TimeSpan.FromHours(estimatedHours);
        }
    }

    internal static void FinishDeliveryWithStatus(int courierId, int deliveryId, DO.OrderStatus status)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            // Manager-only cancellation
            if (status == DO.OrderStatus.Cancelled && courierId != s_dal.Config.ManagerId)
                throw new BO.BlInvalidActionException("Only the manager can set delivery status to Cancelled");

            //1. Validate delivery exists
            var delivery = s_dal.Delivery.Read(deliveryId)
             ?? throw new BO.BlDoesNotExistException($"Delivery with id={deliveryId} does not exist");


            //2. Validate courier is assigned to this delivery (manager may operate via other flows)
            if (courierId != s_dal.Config.ManagerId && delivery.CourierId != courierId)
                throw new BO.BlInvalidActionException("Courier not assigned to this delivery");

            //3. Validate delivery is not already finished
            if (delivery.EndDeliveryTime != null)
                throw new BO.BlInvalidActionException("Delivery already completed");

            //4. Compute end time (ensure not equal to StartDeliveryTime)
            DateTime endTime = AdminManager.Now;
            if (endTime <= delivery.StartDeliveryTime)
                endTime = delivery.StartDeliveryTime.AddMinutes(1);

            //5. Ensure we persist some distance for history
            double? distance = delivery.DelvieryDistance;
            if (!distance.HasValue)
            {
                var order = s_dal.Order.Read(delivery.OrderId);
                if (order is not null)
                {
                    // Prefer cached route distance by vehicle type
                    if (delivery.shippingType == DO.VehicleType.Bike)
                        distance = order.WalkDistanceKm;
                    else
                        distance = order.DriveDistanceKm;

                    // Fallback to air distance (no OSRM call)
                    if (!distance.HasValue || distance.Value <= 0)
                    {
                        try
                        {
                            distance = Tools.CalculateAirDistance(order.Latitude, order.Longitude, s_dal.Config.Latitude ?? 0, s_dal.Config.Longitude ?? 0);
                        }
                        catch
                        {
                            distance = 0;
                        }
                    }
                }
            }

            //6. Update delivery with end time, status, and distance
            var updatedDelivery = delivery with
            {
                EndDeliveryTime = endTime,
                DelvieryDistance = distance,
                Status = status
            };

            //7. Save to database
            s_dal.Delivery.Update(updatedDelivery);

            //8. Notify observers (order lifecycle is derived from deliveries)
            Observers.NotifyItemUpdated(delivery.OrderId);
            Observers.NotifyListUpdated();
        }
    }

    internal static IEnumerable<BO.OpenOrderInList> GetOpenOrdersForCourierSelection(
     int courierId,
     bool onlyWithinPersonalMaxDistance)
    {
        // Step1: Get courier details
        lock (AdminManager.BlMutex) //stage7
        {
            var courier = s_dal.Courier.ReadAll()
            .FirstOrDefault(c => c.Id == courierId)
            ?? throw new BO.BlDoesNotExistException($"Courier with id={courierId} does not exist");

            // Step2: Read all orders
            var allOrders = s_dal.Order.ReadAll();

            // Step3: selectable open orders (same rules as before)
            var openOrders = allOrders.Where(order =>
            {
                var deliveries = s_dal.Delivery
                .ReadAll(d => d.OrderId == order.Id)
                .OrderBy(d => d.StartDeliveryTime)
                .ToList();

                var lastDelivery = deliveries.LastOrDefault();

                if (lastDelivery is null)
                    return true;

                if (lastDelivery.EndDeliveryTime is null)
                    return false;

                if (lastDelivery.Status is null)
                    return false;

                return lastDelivery.Status.Value is DO.OrderStatus.CustomerUnfound or DO.OrderStatus.DeliveryFailed;
            });

            // Step4: Filter by courier's max distance if required
            if (onlyWithinPersonalMaxDistance && courier.MaxDistance.HasValue)
            {
                openOrders = openOrders.Where(order =>
                {
                    double airDistance = Tools.CalculateAirDistance(
                    order.Latitude,
                    order.Longitude,
                    s_dal.Config.Latitude ?? 0,
                    s_dal.Config.Longitude ?? 0);

                    return airDistance <= courier.MaxDistance.Value;
                });
            }

            var openOrdersList = openOrders.ToList();

            return openOrdersList.Select(order =>
            {
                double airDistance = Tools.CalculateAirDistance(
                order.Latitude,
                order.Longitude,
                s_dal.Config.Latitude ?? 0,
                s_dal.Config.Longitude ?? 0);

                DateTime deadline = order.OrderTime.Add(s_dal.Config.MaxSupplyRange);
                DateTime now = AdminManager.Now;
                TimeSpan timeLeft = deadline - now;
                timeLeft = timeLeft > TimeSpan.Zero ? timeLeft : TimeSpan.Zero;

                double? cachedByCourier = courier.CourierType == DO.VehicleType.Bike
                ? order.WalkDistanceKm
                : order.DriveDistanceKm;

                // Estimate travel time based on cached route distance + average speed
                TimeSpan? estimate = EstimateDurationForVehicle(courier.CourierType, order);

                // Use the same schedule calc logic for open list as order list (time-to-complete vs time left)
                var schedule = CalculateScheduleStatusForOrderList(order.Id);

                return new BO.OpenOrderInList
                {
                    OrderId = order.Id,
                    CourierId = courierId,
                    OrderType = (BO.OrderType)order.OrderType,
                    DeliveryAddress = order.Address,
                    DeliveryAirDistance = airDistance,
                    DeliveryDistanceByCourier = cachedByCourier,
                    ActualTimeEstimate = estimate,
                    ScheduleStatusNow = schedule,
                    HowManyTimeLeft = timeLeft,
                    LongestDeliveryTime = deadline,
                    Weight = order.Weight,
                    IsBreakable = order.IsBreakable
                };
            }).ToList();
        }
    }

    private static TimeSpan CalculateCompletionTime(int orderId)
    {
        lock (AdminManager.BlMutex) //stage7
        {
            var order = s_dal.Order.Read(orderId);
            if (order is null)
                return TimeSpan.Zero;

            var lifecycle = CalculateOrderLifecycleStatus(orderId);

            // Closed: time from order creation to completion
            if (lifecycle is BO.OrderStatus.Delivered or BO.OrderStatus.RefusedByCustomer or BO.OrderStatus.Cancelled)
            {
                var lastDelivery = s_dal.Delivery
                .ReadAll(d => d.OrderId == orderId)
                .OrderBy(d => d.StartDeliveryTime)
                .LastOrDefault();

                if (lastDelivery?.EndDeliveryTime is not DateTime end)
                    return TimeSpan.Zero;

                var completion = end - order.OrderTime;
                return completion > TimeSpan.Zero ? completion : TimeSpan.Zero;
            }

            // Open (no active delivery yet): completion time is not applicable => show0
            if (lifecycle == BO.OrderStatus.Open)
                return TimeSpan.Zero;

            // In treatment: elapsed time since the delivery started
            var activeDelivery = s_dal.Delivery
                .ReadAll(d => d.OrderId == orderId)
                .OrderBy(d => d.StartDeliveryTime)
                .LastOrDefault(d => d.EndDeliveryTime is null);

            if (activeDelivery is null)
                return TimeSpan.Zero;

            DateTime now = s_dal.Config.Clock;
            var elapsed = now - activeDelivery.StartDeliveryTime;
            return elapsed > TimeSpan.Zero ? elapsed : TimeSpan.Zero;
        }
    }
}
