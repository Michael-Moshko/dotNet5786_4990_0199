using DalApi;
using DO;
namespace Helpers;
internal static class OrderManager
{
    private static IDal s_dal = Factory.Get; //stage 4

    internal static BO.Order GetOrderDetails(int orderId, int requesterId)
    {
        DO.Order doOrder;
        doOrder = s_dal.Order.Read(orderId);
        return new BO.Order()
        {
            Id = doOrder.Id,
            OrderTime = doOrder.OrderTime,
            Latitude = doOrder.Latitude,
            Longitude = doOrder.Longitude,
            Address = doOrder.Address,
            Description = doOrder.Description,
            OrderType = (BO.OrderType)doOrder.OrderType,
            CustomerPhone = doOrder.CustomerPhone,
            CustomerName = doOrder.CustomerName,
            IsBreakable = doOrder.IsBreakable,
            Weight = doOrder.Weight
        };
    }
    internal static void UpdateOrder(BO.Order order, int requesterId)
    {
        DO.Order doOrder = new()
        {
            Id = order.Id,
            OrderTime = order.OrderTime,
            Latitude = order.Latitude,
            Longitude = order.Longitude,
            Address = order.Address,
            Description = order.Description,
            OrderType = (DO.OrderType)order.OrderType,
            CustomerPhone = order.CustomerPhone,
            CustomerName = order.CustomerName,
            IsBreakable = order.IsBreakable,
            Weight = order.Weight
        };
        s_dal.Order.Update(doOrder);
    }
    /**************************************************/
    internal static void CancelOrder(int orderId, int requesterId)
    {
        var order = s_dal.Order.Read(orderId)
                   ?? throw new Exception($"Order with id={orderId} does not exist");

        var deliveries = s_dal.Delivery
            .ReadAll(d => d.OrderId == orderId)
            .OrderBy(d => d.StartDeliveryTime)
            .ToList();

        var lastDelivery = deliveries.LastOrDefault();

        bool isOpen = lastDelivery is null;
        bool isInTreatment = lastDelivery is not null && lastDelivery.EndDeliveryTime is null;
        bool isSupplied = lastDelivery is not null && lastDelivery.Status == OrderStatus.Delivered;

        if (!isOpen && !isInTreatment || isSupplied)
            throw new Exception("Illegal cancel request: order is already closed and cannot be cancelled.");

        DateTime now = AdminManager.Now;

        if (isOpen)
        {
            var dummyDelivery = new Delivery(
                Id: 0,                     
                OrderId: orderId,
                CourierId: 0,              
                shippingType: VehicleType.Bike,
                StartDeliveryTime: now,    
                EndDeliveryTime: now,      
                DelvieryDistance: null,    
                Status: OrderStatus.Cancelled 
            );

            s_dal.Delivery.Create(dummyDelivery);
        }
        else 
        {
            var updatedDelivery = lastDelivery! with
            {
                EndDeliveryTime = now,          
                Status = OrderStatus.Cancelled  
            };

            s_dal.Delivery.Update(updatedDelivery);
        }

        // requesterId כרגע לא בשימוש – בפרק הרשאות/חריגות תוסיף בדיקות לפי הת\"ז של המבקש
    }
    /**************************************************/
    internal static void DeleteOrder(int orderId, int requesterId)
    {
        throw new InvalidOperationException("Orders cannot be deleted from the system.");
    }
    internal static void AddOrder(BO.Order order, int requesterId)
    {
        DO.Order doOrder = new()
        {
            Id = order.Id,
            OrderTime = order.OrderTime,
            Latitude = order.Latitude,
            Longitude = order.Longitude,
            Address = order.Address,
            Description = order.Description,
            OrderType = (DO.OrderType)order.OrderType,
            CustomerPhone = order.CustomerPhone,
            CustomerName = order.CustomerName,
            IsBreakable = order.IsBreakable,
            Weight = order.Weight
        };
        s_dal.Order.Create(doOrder);
    }
    internal static void CompleteOrderHandling(int requesterId, int courierId, int deliveryId)
    {
        // 1. להביא את המשלוח מה-DAL
        var delivery = s_dal.Delivery.Read(deliveryId)
                      ?? throw new Exception($"Delivery with id={deliveryId} does not exist");

        // 2. בדיקה שהוא שייך לשליח הנכון
        if (delivery.CourierId != courierId)
            throw new Exception("Courier is not allowed to complete this delivery.");

        // 3. בדיקה שהמשלוח עדיין פעיל (לא הושלם / לא בוטל כבר)
        if (delivery.EndDeliveryTime is not null)
            throw new Exception("Delivery is already completed and cannot be completed again.");

        // 4. סיום המשלוח כ'סופק' לפי שעון המערכת
        DateTime now = AdminManager.Now;

        var updated = delivery with
        {
            EndDeliveryTime = now,
            Status = OrderStatus.Delivered
        };

        s_dal.Delivery.Update(updated);
    }

    internal static void ChooseOrderForTreatment(int requesterId, int courierId, int orderId)
    {
        // Step 1: Validate that the order exists
        var order = s_dal.Order.Read(orderId)
                   ?? throw new Exception($"Order with id={orderId} does not exist");

        // Step 2: Validate that the courier exists
        var courier = s_dal.Courier.ReadAll()
                     .FirstOrDefault(c => c.Id == courierId)
                     ?? throw new Exception($"Courier with id={courierId} does not exist");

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
            throw new Exception($"Order with id={orderId} is already in treatment and cannot be selected");

        if (isClosed)
            throw new Exception($"Order with id={orderId} is already closed and cannot be selected for treatment");

        // Step 6: Get current system time from AdminManager
        DateTime now = AdminManager.Now;

        // Step 7: Create a new delivery record with the order and courier
        var newDelivery = new DO.Delivery(
            Id: 0,                                      // Will be auto-generated by Create
            OrderId: orderId,
            CourierId: courierId,
            shippingType: courier.CourierType,          // Use courier's vehicle type
            StartDeliveryTime: now,                     // Entry time for handling
            EndDeliveryTime: null,                      // Not finished yet
            DelvieryDistance: null,                     // Not determined yet
            Status: DO.OrderStatus.DeliveryFailed       // Default status, will be updated when completed
        );

        // Step 8: Attempt to create the delivery in the data layer
        s_dal.Delivery.Create(newDelivery);
    }

}