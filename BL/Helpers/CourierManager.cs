using DalApi;
namespace Helpers;
/// <summary>
/// I used copilot to all of those methods, I gave him the method signatures and what I want to do in each method
/// </summary>
internal static class CourierManager
{
    private static IDal s_dal = Factory.Get; //stage 4
    internal static string GetUserType(int userId)
    {
        // Get all couriers from DAL
        var allCouriers = s_dal.Courier.ReadAll();
        
        // Check if the user is a courier
        var courier = allCouriers.FirstOrDefault(c => c.Id == userId);
        
        if (courier != null)
        {
            return "Courier";
        }
        
        // Check if the user is a manager
        if (s_dal.Config.ManagerId == userId)
        {
            return "Manager";
        }
        
        // Default case - not found
        throw new UnauthorizedAccessException("User not found or invalid credentials");
    }
    internal static TimeSpan GetDeliveryDuration(DO.Delivery delivery)
    {
        if (delivery.EndDeliveryTime.HasValue)
        {
            return delivery.EndDeliveryTime.Value - delivery.StartDeliveryTime;
        }
        return TimeSpan.Zero;
    }

    internal static (int onTime, int late) GetDeliveryStats(int courierId)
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
            var duration = GetDeliveryDuration(delivery);
            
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



    internal static BO.CourierInList CreateCourierInList(DO.Courier courier)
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

    internal static IEnumerable<BO.CourierInList> CreateEnumerableForCourierInList()
    {
        var allCouriers = s_dal.Courier.ReadAll();
        return allCouriers.Select(c => CreateCourierInList(c));
    }
 
    internal static BO.Courier CreateCourier(int CourierId)
    {
        var courier = s_dal.Courier.ReadAll()
            .FirstOrDefault(d => d.Id == CourierId);

        return new BO.Courier
        {
            Id = courier.Id,
            Name = courier.FullName,
            Phone = courier.PhoneNumber,
            Email = courier.Email,
            Password = courier.Password,
            IsActive = courier.IsActive,
            VehicleType = (BO.VehicleType)courier.CourierType,
            MaxDistance = courier.MaxDistance,
            StartWorkTime = courier.StartWorkTime,
            AmountOfDeliveriesMade = GetDeliveryStats(courier.Id).onTime,
            AmountOfDeliveriesMadeLate = GetDeliveryStats(courier.Id).late,
            CourierOrderInProgress = GetOrderInProgress(courier.Id)
        };
    }

    internal static BO.OrderInProgress? GetOrderInProgress(int courierId)
    {
        var deliveryInProgress = s_dal.Delivery.ReadAll()
            .FirstOrDefault(d => d.CourierId == courierId && d.EndDeliveryTime == null);
        if (deliveryInProgress == null)
        {
            return null;
        }
        var order = s_dal.Order.Read(deliveryInProgress.OrderId);
        var deliveryAirDistance = CalculateAirDistance(order.Latitude, order.Longitude);

        return new BO.OrderInProgress
        {
            OrderId = deliveryInProgress.OrderId,
            DeliveryId = deliveryInProgress.Id,
            OrderType = (BO.OrderType)order.OrderType,
            OrderDocumentation = order.Description,
            OrderAddress = order.Address,
            OrderWeight = order.Weight,
            IsOrderBreakable = order.IsBreakable,
            DeliveryAirDistance = CalculateAirDistance(order.Latitude, order.Longitude),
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
    

    internal static double CalculateAirDistance(double targetLatitude, double targetLongitude)
    {
        var companyLatitude = s_dal.Config.Latitude;
        var companyLongitude = s_dal.Config.Longitude;
    
        if (!companyLatitude.HasValue || !companyLongitude.HasValue)
        {
            throw new InvalidOperationException("Company coordinates are not configured");
        }
    
        // Haversine formula for calculating distance between two coordinates
        const double earthRadiusKm = 6371.0;
    
        var dLat = DegreesToRadians(targetLatitude - companyLatitude.Value);
        var dLon = DegreesToRadians(targetLongitude - companyLongitude.Value);
    
        var lat1Rad = DegreesToRadians(companyLatitude.Value);
        var lat2Rad = DegreesToRadians(targetLatitude);
    
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2) * 
                Math.Cos(lat1Rad) * Math.Cos(lat2Rad);
    
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    
        return earthRadiusKm * c;
    }
    private static double DegreesToRadians(double degrees)
    {
        return degrees * Math.PI / 180.0;
    }

    internal static DateTime CalculateEstimatedDeliveryTime(DateTime startTime, BO.VehicleType vehicleType, double airDistance)
    {
        var averageSpeedKmh = vehicleType switch
        {
            BO.VehicleType.Bike => s_dal.Config.BicycleAverageSpeedKmh,
            BO.VehicleType.Motorcycle => s_dal.Config.MotorcycleAverageSpeedKmh,
            BO.VehicleType.Car => s_dal.Config.CarAverageSpeedKmh,
            BO.VehicleType.Truck => s_dal.Config.TruckAverageSpeedKmh,
            _ => throw new ArgumentException($"Unknown vehicle type: {vehicleType}")
        };
        
        if (averageSpeedKmh <= 0)
        {
            throw new InvalidOperationException($"Invalid average speed configured for {vehicleType}");
        }
        
        var travelTimeHours = airDistance / averageSpeedKmh;
        var travelTime = TimeSpan.FromHours(travelTimeHours);
        
        return startTime.Add(travelTime);
    }
    internal static TimeSpan CalculateTimeRemaining(DateTime startDeliveryTime)
    {
        var currentTime = s_dal.Config.Clock;
        var maxSupplyRange = s_dal.Config.MaxSupplyRange;
        var deadline = startDeliveryTime.Add(maxSupplyRange);
        
        return deadline - currentTime;
    }
    internal static BO.ScheduleStatus CalculateScheduleStatus(DateTime startDeliveryTime)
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

    internal static BO.ScheduleStatus CalculateScheduleStatusForDelivery(DO.Delivery delivery)
    {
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

    internal static BO.HowTheOrderIsDone CalculateOrderStatus(int orderId)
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
    internal static void DeleteCourier(int courierId)
    {
        // Check if courier has any deliveries (past or in progress)
        var courierDeliveries = s_dal.Delivery.ReadAll()
            .Where(d => d.CourierId == courierId);
        
        if (courierDeliveries.Any())
        {
            throw new InvalidOperationException(
                $"Cannot delete courier {courierId}. Courier has delivery history or active deliveries.");
        }
        
        // If no deliveries exist, proceed with deletion
        s_dal.Courier.Delete(courierId);
    }
    internal static void AddNewCourier(BO.Courier courier)
    {
        // Check if courier with same ID already exists
        var existingCourier = s_dal.Courier.ReadAll()
            .FirstOrDefault(c => c.Id == courier.Id);
        
        if (existingCourier != null)
        {
            throw new InvalidOperationException($"Courier with ID {courier.Id} already exists");
        }
        
        // Validate Israeli ID (must be 9 digits and pass checksum)
        if (!IsValidIsraeliId(courier.Id))
        {
            throw new ArgumentException($"Invalid Israeli ID: {courier.Id}");
        }
        
        // Validate Israeli phone number (starts with 0, exactly 10 digits)
        if (!IsValidIsraeliPhone(courier.Phone))
        {
            throw new ArgumentException($"Invalid Israeli phone number format: {courier.Phone}. Must start with 0 and contain exactly 10 digits");
        }
        
        // Validate email format
        if (!IsValidEmail(courier.Email))
        {
            throw new ArgumentException($"Invalid email format: {courier.Email}");
        }
        
        // Validate max distance
        if (courier.MaxDistance.HasValue)
        {
            if (courier.MaxDistance.Value < 0)
            {
                throw new ArgumentException("Maximum distance cannot be negative");
            }
            
            var configMaxDistance = s_dal.Config.MaxAirDistanceKm;
            if (configMaxDistance.HasValue && courier.MaxDistance.Value > configMaxDistance.Value)
            {
                throw new ArgumentException($"Maximum distance ({courier.MaxDistance.Value} km) exceeds system limit ({configMaxDistance.Value} km)");
            }
        }
        
        // Map BO.Courier to DO.Courier
        var doCourier = new DO.Courier(
            Id: courier.Id,
            Password: courier.Password,
            FullName: courier.Name,
            PhoneNumber: courier.Phone,
            Email: courier.Email,
            CourierType: (DO.VehicleType)courier.VehicleType,
            StartWorkTime: courier.StartWorkTime,
            MaxDistance: courier.MaxDistance,
            IsActive: courier.IsActive
        );
        
        // Add to database
        s_dal.Courier.Create(doCourier);
    }



    private static bool IsValidIsraeliId(int id)
    {
        string idStr = id.ToString();
        
        // Must be exactly 9 digits
        if (idStr.Length != 9 || !idStr.All(char.IsDigit))
        {
            return false;
        }
        
        // Israeli ID checksum algorithm
        int sum = 0;
        for (int i = 0; i < 9; i++)
        {
            int digit = int.Parse(idStr[i].ToString());
            int step = ((i % 2) + 1) * digit;
            sum += step > 9 ? step - 9 : step;
        }
        
        return sum % 10 == 0;
    }

    private static bool IsValidIsraeliPhone(string phone)
    {
        // Remove any whitespace or dashes
        string cleanPhone = new string(phone.Where(char.IsDigit).ToArray());
        
        // Must start with 0 and have exactly 10 digits
        return cleanPhone.Length == 10 && cleanPhone.StartsWith("0");
    }

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }
        
        try
        {
            // Basic email validation using regex pattern
            var emailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
            return System.Text.RegularExpressions.Regex.IsMatch(email, emailPattern);
        }
        catch
        {
            return false;
        }
    }

    internal static void UpdateCourier(int requesterId, int courierId, BO.Courier courier)
    {
        // Verify courier exists
        var existingCourier = s_dal.Courier.ReadAll()
            .FirstOrDefault(c => c.Id == courierId);
        
        if (existingCourier == null)
        {
            throw new ArgumentException($"Courier with ID {courierId} does not exist");
        }
        
        // Verify the courier object's ID matches the target ID
        if (courier.Id != courierId)
        {
            throw new ArgumentException($"Cannot change courier ID from {courierId} to {courier.Id}");
        }
        
        // Check authorization and restricted fields
        bool isManager = requesterId == s_dal.Config.ManagerId;
        bool isCourier = requesterId == courierId;
        
        if (!isManager && !isCourier)
        {
            throw new UnauthorizedAccessException("Only the courier themselves or a manager can update courier details");
        }
        
        // Check for attempts to modify restricted fields
        if (courier.StartWorkTime != existingCourier.StartWorkTime)
        {
            throw new UnauthorizedAccessException("Cannot modify StartWorkTime");
        }
        
        // Couriers cannot modify their own IsActive status
        if (isCourier && !isManager && courier.IsActive != existingCourier.IsActive)
        {
            throw new UnauthorizedAccessException("Couriers cannot modify their own IsActive status");
        }
        
        // Validate phone number
        if (!IsValidIsraeliPhone(courier.Phone))
        {
            throw new ArgumentException($"Invalid Israeli phone number format: {courier.Phone}. Must start with 0 and contain exactly 10 digits");
        }
        
        // Validate email format
        if (!IsValidEmail(courier.Email))
        {
            throw new ArgumentException($"Invalid email format: {courier.Email}");
        }
        
        // Validate max distance
        if (courier.MaxDistance.HasValue)
        {
            if (courier.MaxDistance.Value < 0)
            {
                throw new ArgumentException("Maximum distance cannot be negative");
            }
            
            var configMaxDistance = s_dal.Config.MaxAirDistanceKm;
            if (configMaxDistance.HasValue && courier.MaxDistance.Value > configMaxDistance.Value)
            {
                throw new ArgumentException($"Maximum distance ({courier.MaxDistance.Value} km) exceeds system limit ({configMaxDistance.Value} km)");
            }
        }
        
        // Map BO.Courier to DO.Courier, preserving restricted fields
        var updatedCourier = new DO.Courier(
            Id: existingCourier.Id, // Preserve original ID
            Password: courier.Password,
            FullName: courier.Name,
            PhoneNumber: courier.Phone,
            Email: courier.Email,
            CourierType: (DO.VehicleType)courier.VehicleType,
            StartWorkTime: existingCourier.StartWorkTime,  // Preserve original StartWorkTime
            MaxDistance: courier.MaxDistance,
            IsActive: courier.IsActive
        );
        
        // Update in database
        s_dal.Courier.Update(updatedCourier);
    }
}

