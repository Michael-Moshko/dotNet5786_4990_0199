using DalApi;
namespace Helpers;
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

    internal static IEnumerable<BO.CourierInList> CreateEnumerableForCourierInList()
    {
        var allCouriers = s_dal.Courier.ReadAll();
        return allCouriers.Select(c => 
        {
            var (onTime, late) = GetDeliveryStats(c.Id);

            return new BO.CourierInList
            {
                CourierID = c.Id,
                CourierName = c.FullName,
                IsActive = c.IsActive,
                CourierType = (BO.VehicleType)c.CourierType,
                StartWorkTime = c.StartWorkTime,
                TotalOrdersDeliveredInTime = onTime,
                TotalOrdersDeliveredLate = late,
                IdOfOrderInDelivery = s_dal.Delivery.ReadAll()
                                        .Where(d => d.CourierId == c.Id && d.EndDeliveryTime == null)
                                        .Select(d => (int?)d.OrderId)
                                        .FirstOrDefault()
            };
        });
    }
}
