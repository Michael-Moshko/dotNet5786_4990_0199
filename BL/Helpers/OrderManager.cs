using BlApi;
using BO;
using DalApi;
using DO;

namespace Helpers;

internal static class OrderManager
{
    internal static ObserverManager Observers = new(); //stage5 
    private static IDal s_dal = DalApi.Factory.Get; //stage4

    private static TimeSpan CalculateTimeRemaining(int orderId)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            // Get the order
            var order = s_dal.Order.Read(orderId);
            if (order is null)
                return TimeSpan.Zero;

            // Get all deliveries for this order
            var deliveries = s_dal.Delivery
                .ReadAll(d => d.OrderId == orderId)
                .OrderBy(d => d.StartDeliveryTime)
                .ToList();

            // Get the last delivery (most recent)
            var lastDelivery = deliveries.LastOrDefault();

            // If no delivery exists or delivery has ended (closed order), return 00:00:00
            if (lastDelivery is null || lastDelivery.EndDeliveryTime is not null)
                return TimeSpan.Zero;

            // For open orders, calculate time from order start time
            DateTime maxDeliveryTime = order.OrderTime.Add(s_dal.Config.MaxSupplyRange);
            DateTime now = AdminManager.Now;

            TimeSpan remaining = maxDeliveryTime - now;

            // Return zero if time has already passed
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }
    }

    internal static BO.Order GetOrderDetails(int orderId, int requesterId)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            DO.Order doOrder;
            doOrder = s_dal.Order.Read(orderId) ?? throw new BO.BlDoesNotExistException($"Order with id={orderId} does not exist");

            // IMPORTANT: Do NOT call external geocoding APIs on read/list operations.
            // Coordinates are calculated only on AddOrder or when the order address changes in UpdateOrderDetails.
            double latitude = doOrder.Latitude;
            double longitude = doOrder.Longitude;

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
                AirDistance = Tools.CalculateAirDistance(
                    doOrder.Latitude,
                    doOrder.Longitude,
                    s_dal.Config.Latitude ?? 0,
                    s_dal.Config.Longitude ?? 0),
                EstimateDeliveryTime = CalculateEstimatedDeliveryTime(orderId),
                MaxDeliveryTime = CalculateMaxDeliveryTime(orderId),
                OrderStatus = (BO.OrderStatus)CourierManager.CalculateOrderStatus(orderId),
                ScheduleStatus = lastDelivery != null
                    ? (BO.ScheduleStatus)CourierManager.CalculateScheduleStatusForDelivery(lastDelivery)
                    : BO.ScheduleStatus.OnTime, // Default for orders without deliveries
                TimeLeft = CalculateTimeRemaining(orderId),
                DeliveriesOfThisOrder = GetDeliveriesForOrder(orderId),
            };
        }
    }

    internal static void DeleteOrder(int orderId, int requesterId)
    {
        throw new BO.BlInvalidActionException("Orders cannot be deleted from the system.");
    }

    internal static void AddOrder(BO.Order order, int requesterId)
        => AddOrderAsync(order, requesterId).GetAwaiter().GetResult();

    internal static async Task AddOrderAsync(BO.Order order, int requesterId)
    {
        // ALWAYS get fresh coordinates from address - don't trust incoming coordinates
        var coordinates = await Tools.GetCoordinatesFromAddressAsync(order.Address).ConfigureAwait(false);
        
        if (coordinates is null)
        {
            throw new BO.BlInvalidValueException($"Could not geocode address: {order.Address}. Please verify the address is valid.");
        }

        // Pre-calc route distances once (nullable on failure)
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
            Id = 0, // Changed from 8 to 0 for auto-generation
            OrderTime = order.OrderOpenTime,
            Latitude = coordinates.Value.Latitude,  // Use API coordinates
            Longitude = coordinates.Value.Longitude, // Use API coordinates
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
            lock (AdminManager.BlMutex) //stage 7            
                s_dal.Order.Create(doOrder);
        }
        catch (DO.DalAlreadyExistsException ex)
        {
            throw new BO.BlAlreadyExistsException($"Order with ID {order.OrderId} already exists", ex);
        }
        catch (Exception ex)
        {
            throw new BO.BlInvalidActionException($"Failed to create order: {ex.Message}", ex);
        }
        Observers.NotifyListUpdated(); //stage 5
    }
    
    internal static void ChooseOrderForTreatment(int requesterId, int courierId, int orderId)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            // Step 1: Validate that the order exists
            var order = s_dal.Order.Read(orderId)
                   ?? throw new BO.BlDoesNotExistException($"Order with id={orderId} does not exist");

            // Step 2: Validate that the courier exists
            var courier = s_dal.Courier.ReadAll()
                         .FirstOrDefault(c => c.Id == courierId)
                         ?? throw new BO.BlDoesNotExistException($"Courier with id={courierId} does not exist");

            // Step 3: Check all deliveries for this order to determine its current state
            var deliveries = s_dal.Delivery
                .ReadAll(d => d.OrderId == orderId)
                .OrderBy(d => d.StartDeliveryTime)
                .ToList();

            var lastDelivery = deliveries.LastOrDefault();

            // Step 4: Determine order state
            bool isOpen = lastDelivery is null;
            bool isInTreatment = lastDelivery is not null && lastDelivery.EndDeliveryTime is null;
            bool isClosed = lastDelivery is not null && lastDelivery.EndDeliveryTime is not null;

            // Step 5: Validate that order is open (not in treatment and not closed)
            if (isInTreatment)
                throw new BO.BlInvalidActionException($"Order with id={orderId} is already in treatment and cannot be selected");

            if (isClosed)
                throw new BO.BlInvalidActionException($"Order with id={orderId} is already closed and cannot be selected for treatment");

            // Step 6: Get current system time from AdminManager
            DateTime now = AdminManager.Now;

            // Step 7: Calculate actual route distance based on courier vehicle type
            double? actualDistance = CalculateActualRouteDistance(courierId, orderId);

            // Step 8: Create a new delivery record with the order and courier
            var newDelivery = new DO.Delivery(
                Id: 0,
                OrderId: orderId,
                CourierId: courierId,
                shippingType: (DO.VehicleType)courier.CourierType,
                StartDeliveryTime: now,                     // Entry time for handling
                EndDeliveryTime: null,                      // Not finished yet
                DelvieryDistance: actualDistance,           // Use calculated route distance
                Status: null       // Default status, will be updated when completed
            );

            // Step 9: Attempt to create the delivery in the data layer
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
        lock (AdminManager.BlMutex) //stage 7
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
                EndOrderStatus = (BO.OrderStatus?)delivery.Status,
                EndDeliverTime = delivery.EndDeliveryTime
            })
            .ToList();
        }
    }

    internal static int[] GetOrderSummary()
    {
        // Array size: 5 OrderStatus values × 3 ScheduleStatus values = 15
        int[] summary = new int[15];

        lock (AdminManager.BlMutex) //stage 7
        {
            // Get all orders
            var allOrders = s_dal.Order.ReadAll();

            // Group orders by their OrderStatus and ScheduleStatus combination
            var groupedOrders = allOrders
                .Select(order =>
                {
                    var deliveries = s_dal.Delivery
                        .ReadAll(d => d.OrderId == order.Id)
                        .OrderBy(d => d.StartDeliveryTime)
                        .ToList();

                    var lastDelivery = deliveries.LastOrDefault();

                    var orderStatus = (BO.OrderStatus)CourierManager.CalculateOrderStatus(order.Id);
                    var scheduleStatus = (BO.ScheduleStatus)CourierManager.CalculateScheduleStatusForDelivery(lastDelivery!);

                    return new { OrderStatus = orderStatus, ScheduleStatus = scheduleStatus };
                })
                .GroupBy(x => new { x.OrderStatus, x.ScheduleStatus });

            // Populate the summary array from grouped results
            foreach (var group in groupedOrders)
            {
                int orderStatusIndex = (int)group.Key.OrderStatus;
                int scheduleStatusIndex = (int)group.Key.ScheduleStatus;
                int arrayIndex = (orderStatusIndex * 3) + scheduleStatusIndex;

                summary[arrayIndex] = group.Count();
            }

            return summary;
        }
    }

    private static TimeSpan CalculateCompletionTime(int orderId)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            // Get the order
            var order = s_dal.Order.Read(orderId);
            if (order is null)
                return TimeSpan.Zero;

            // Get all deliveries for this order
            var deliveries = s_dal.Delivery
                .ReadAll(d => d.OrderId == orderId)
                .OrderBy(d => d.StartDeliveryTime)
                .ToList();

            // Get the last delivery (most recent)
            var lastDelivery = deliveries.LastOrDefault();

            // If no delivery exists or delivery hasn't ended (order is still open/in treatment), return 00:00:00
            if (lastDelivery is null || lastDelivery.EndDeliveryTime is null)
                return TimeSpan.Zero;

            // Calculate the difference between order start time and delivery end time
            TimeSpan completionTime = lastDelivery.EndDeliveryTime.Value - order.OrderTime;

            // Ensure non-negative value
            return completionTime > TimeSpan.Zero ? completionTime : TimeSpan.Zero;
        }
    }

    private static IEnumerable<BO.OrderInList> ConvertToOrderInList(IEnumerable<DO.Order> orders)
    {
        lock (AdminManager.BlMutex) //stage 7
        {
            return orders.Select(order =>
            {
                // Get all deliveries for this order, sorted by start time
                var deliveries = s_dal.Delivery
                    .ReadAll(d => d.OrderId == order.Id)
                    .OrderBy(d => d.StartDeliveryTime)
                    .ToList();

                // Get the most recent delivery
                var lastDelivery = deliveries.LastOrDefault();

                // Build the OrderInList object
                return new BO.OrderInList
                {
                    OrderId = order.Id,
                    DeliveryId = lastDelivery?.Id,
                    OrderType = (BO.OrderType)order.OrderType,
                    OrderStatus = (BO.OrderStatus)CourierManager.CalculateOrderStatus(order.Id),
                    ScheduleStatus = (BO.ScheduleStatus)CourierManager.CalculateScheduleStatus(order.OrderTime),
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
        lock (AdminManager.BlMutex) //stage 7
        {
            // Step 1: Validate that the order exists
            var order = s_dal.Order.Read(orderId)
                   ?? throw new BO.BlDoesNotExistException($"Order with id={orderId} does not exist");

            // Step 2: Get all deliveries for this order
            var deliveries = s_dal.Delivery
                .ReadAll(d => d.OrderId == orderId)
                .OrderBy(d => d.StartDeliveryTime)
                .ToList();

            // Step 3: Get the last delivery (most recent)
            var lastDelivery = deliveries.LastOrDefault();

            // Step 4: Determine order state
            bool isOpen = lastDelivery is null;
            bool isInTreatment = lastDelivery is not null && lastDelivery.EndDeliveryTime is null;
            bool isClosed = lastDelivery is not null && lastDelivery.EndDeliveryTime is not null;

            // Step 5: If order is closed, throw exception
            if (isClosed)
                throw new BO.BlInvalidActionException($"Order with id={orderId} is already closed and cannot be cancelled");

            // Step 6: Get current system time
            DateTime now = AdminManager.Now;

            // Step 7: Handle cancellation based on order state
            if (isOpen)
            {
                // Order is open without delivery - create new delivery with cancelled status
                var cancelledDelivery = new DO.Delivery(
                    Id: 0,                                  // Auto-generated
                    OrderId: orderId,
                    CourierId: 0,                           // No courier assigned
                    shippingType: DO.VehicleType.Bike,      // Default vehicle type
                    StartDeliveryTime: now,                 // Start and end are the same
                    EndDeliveryTime: now,                   // Immediate cancellation
                    DelvieryDistance: null,                 // No distance travelled
                    Status: DO.OrderStatus.Cancelled        // Cancelled status
                );

                try
                {
                    s_dal.Delivery.Create(cancelledDelivery);
                }
                catch (DO.DalAlreadyExistsException ex)
                {
                    throw new BO.BlAlreadyExistsException($"Delivery for cancelled order {orderId} already exists", ex);
                }
                catch (Exception ex)
                {
                    throw new BO.BlInvalidActionException($"Failed to create cancellation delivery for order {orderId}: {ex.Message}", ex);
                }
                Observers.NotifyListUpdated(); //stage 5
            }
            else if (isInTreatment)
            {
                // Order is in treatment - update existing delivery to cancelled
                var updatedDelivery = lastDelivery! with
                {
                    EndDeliveryTime = now,
                    Status = DO.OrderStatus.Cancelled
                };

                try
                {
                    s_dal.Delivery.Update(updatedDelivery);
                }
                catch (DO.DalDoesNotFoundException ex)
                {
                    throw new BO.BlDoesNotExistException($"Delivery for order {orderId} does not exist", ex);
                }
                catch (Exception ex)
                {
                    throw new BO.BlInvalidActionException($"Failed to update delivery for cancelled order {orderId}: {ex.Message}", ex);
                }
                Observers.NotifyItemUpdated(updatedDelivery.Id); //stage 5
            }
        }
    }

    internal static void CompleteDelivery(int courierId, int deliveryId)
    {
        
      
        // Step 1: Validate that the delivery exists
        var delivery = s_dal.Delivery.ReadAll()
        .FirstOrDefault(d => d.Id == deliveryId)
        ?? throw new BO.BlDoesNotExistException($"Delivery with id={deliveryId} does not exist");


        // Step 2: Validate that the courier is assigned to this delivery
        if (delivery.CourierId != courierId)
            throw new BO.BlInvalidActionException($"Courier with id={courierId} is not assigned to delivery with id={deliveryId}");

        // Step 3: Validate that the delivery is not already completed
        if (delivery.EndDeliveryTime is not null)
            throw new BO.BlInvalidActionException($"Delivery with id={deliveryId} is already completed");

        // Step 4: Get current system time
        DateTime now = AdminManager.Now;

        // Step 5: Update the delivery with end time and status
        var updatedDelivery = delivery with
        {
            EndDeliveryTime = now,
            Status = DO.OrderStatus.Delivered
        };


        // Step 6: Update the delivery in the data layer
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

                return new BO.ClosedDeliveryInList
                {
                    DeliveryId = delivery.Id,
                    OrderId = delivery.OrderId,
                    OrderType = order != null ? (BO.OrderType)order.OrderType : BO.OrderType.Pots,
                    OrderAddress = order?.Address ?? string.Empty,
                    DeliveryTotalTime = delivery.EndDeliveryTime!.Value - delivery.StartDeliveryTime,
                    OrderEndStatus = (BO.OrderStatus)delivery.Status.GetValueOrDefault(),
                    CourierType = (BO.VehicleType)delivery.shippingType,
                    DeliveryDistanceByCourier = delivery.DelvieryDistance
                };
            });
        }
    }
    private static TimeSpan? EstimateDurationForCourier(DO.VehicleType courierType, DO.Order order)
    {
        // Pick cached distance by courier type
        double? distanceKm = courierType == DO.VehicleType.Bike
            ? order.WalkDistanceKm
            : order.DriveDistanceKm;

        // If we don't have cached route distance (and we must not call OSRM here), fall back to air distance.
        if (!distanceKm.HasValue || distanceKm.Value <=0)
        {
            try
            {
                lock (AdminManager.BlMutex) //stage 7
                {
                    distanceKm = Tools.CalculateAirDistance(
                    order.Latitude,
                    order.Longitude,
                    s_dal.Config.Latitude,
                    s_dal.Config.Longitude);
                }
            }
            catch
            {
                return null;
            }
        }
        lock (AdminManager.BlMutex) //stage 7
        {
            double speedKmh = courierType switch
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
    }

    internal static IEnumerable<BO.OpenOrderInList> GetOpenOrdersForCourierSelection(
        int courierId,
        bool onlyWithinPersonalMaxDistance)
    {
        // Step1: Get courier details
        lock (AdminManager.BlMutex) //stage 7
        {
            var courier = s_dal.Courier.ReadAll()
            .FirstOrDefault(c => c.Id == courierId)
            ?? throw new BO.BlDoesNotExistException($"Courier with id={courierId} does not exist");

            // Step 2: Read all orders
            var allOrders = s_dal.Order.ReadAll();

            // Step 3: Filter orders that are selectable ("open for picking") according to project rules:
            // - Delivered / RefusedByCustomer / Cancelled => order is closed => NOT pickable.
            // - CustomerUnfound => delivery closed, order re-opens => pickable.
            // - DeliveryFailed => delivery closed immediately, order stays open => pickable.
            // - Active delivery (EndDeliveryTime == null) => order in progress => NOT pickable.
            // - No delivery exists yet => pickable.
            var openOrders = allOrders.Where(order =>
            {
                var deliveries = s_dal.Delivery
                    .ReadAll(d => d.OrderId == order.Id)
                    .OrderBy(d => d.StartDeliveryTime)
                    .ToList();

                var lastDelivery = deliveries.LastOrDefault();

                // never assigned yet
                if (lastDelivery is null)
                    return true;

                // currently being delivered
                if (lastDelivery.EndDeliveryTime is null)
                    return false;

                // delivery already closed: must have a status to decide
                if (lastDelivery.Status is null)
                    return false;

                // re-pickable outcomes only
                return lastDelivery.Status.Value is DO.OrderStatus.CustomerUnfound or DO.OrderStatus.DeliveryFailed;
            });

            // Step 4: Filter by courier's max distance if required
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

            // Step 5: materialize once
            var openOrdersList = openOrders.ToList();

            return openOrdersList.Select(order =>
            {
                double airDistance = Tools.CalculateAirDistance(
                    order.Latitude,
                    order.Longitude,
                    s_dal.Config.Latitude ?? 0,
                    s_dal.Config.Longitude ?? 0);

                DateTime maxDeliveryTime = order.OrderTime.Add(s_dal.Config.MaxSupplyRange);
                DateTime now = AdminManager.Now;
                TimeSpan timeLeft = maxDeliveryTime - now;
                timeLeft = timeLeft > TimeSpan.Zero ? timeLeft : TimeSpan.Zero;

                double? cachedByCourier = courier.CourierType == DO.VehicleType.Bike
                    ? order.WalkDistanceKm
                    : order.DriveDistanceKm;

                // Estimate travel time based on cached route distance + average speed
                TimeSpan? estimate = EstimateDurationForCourier(courier.CourierType, order);

                return new BO.OpenOrderInList
                {
                    OrderId = order.Id,
                    CourierId = courierId,
                    OrderType = (BO.OrderType)order.OrderType,
                    DeliveryAddress = order.Address,
                    DeliveryAirDistance = airDistance,
                    DeliveryDistanceByCourier = cachedByCourier,
                    ActualTimeEstimate = estimate,
                    ScheduleStatusNow = (BO.ScheduleStatus)CourierManager.CalculateScheduleStatus(order.OrderTime),
                    HowManyTimeLeft = timeLeft,
                    LongestDeliveryTime = maxDeliveryTime,
                    Weight = order.Weight,
                    IsBreakable = order.IsBreakable
                };
            }).ToList();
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
        lock (AdminManager.BlMutex) //stage 7
        {
            // 1. Validate delivery exists
            var delivery = s_dal.Delivery.Read(deliveryId);

            // 2. Validate courier is assigned to this delivery
            if (delivery.CourierId != courierId)
                throw new BlInvalidActionException("Courier not assigned to this delivery");

            // 3. Validate delivery is not already finished
            if (delivery.EndDeliveryTime != null)
                throw new BlInvalidActionException("Delivery already completed");

            // 4. Update delivery with end time and status
            var updatedDelivery = delivery with
            {
                EndDeliveryTime = AdminManager.Now,
                Status = status  // ✅ Sets the final status
            };

            // 5. Save to database
            s_dal.Delivery.Update(updatedDelivery);

        }
        // 6. Notify observers (triggers UI refresh)
        Observers.NotifyItemUpdated(deliveryId);
        Observers.NotifyListUpdated();
    }
}
