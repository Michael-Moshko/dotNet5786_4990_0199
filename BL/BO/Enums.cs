namespace BO;

/// <summary>
/// Represents the types of vehicles available for delivery operations.
/// </summary>
public enum VehicleType
{
    /// <summary>
    /// Bicycle for small, lightweight deliveries.
    /// </summary>
    Bike,
    
    /// <summary>
    /// Motorcycle for medium-sized deliveries.
    /// </summary>
    Motorcycle,
    
    /// <summary>
    /// Car for standard deliveries.
    /// </summary>
    Car,
    
    /// <summary>
    /// Truck for large or bulk deliveries.
    /// </summary>
    Truck
}

/// <summary>
/// Represents the possible statuses of an order delivery.
/// </summary>
public enum OrderStatus
{
    /// <summary>
    /// Order has been placed but not yet assigned to a courier.
    /// </summary>
    Open,  // ✅ Changed from "Ordered"
    
    /// <summary>
    /// Order is currently being delivered by a courier.
    /// </summary>
    InTreatment,
    
    /// <summary>
    /// Order was successfully delivered.
    /// </summary>
    Delivered,
    
    /// <summary>
    /// Customer could not be located at the delivery address.
    /// </summary>
    CustomerUnfound,
    
    /// <summary>
    /// Customer refused to accept the delivery.
    /// </summary>
    RefusedByCustomer,
    
    /// <summary>
    /// Delivery attempt failed for other reasons.
    /// </summary>
    DeliveryFailed,
    
    /// <summary>
    /// Order was cancelled.
    /// </summary>
    Cancelled
}

/// <summary>
/// Represents the types of products that can be ordered.
/// </summary>
public enum OrderType
{
    /// <summary>
    /// Cooking pots and similar items.
    /// </summary>
    Pots,
    
    /// <summary>
    /// Pans and frying equipment.
    /// </summary>
    Pans,
    
    /// <summary>
    /// Knives, forks, spoons, and other eating utensils.
    /// </summary>
    Cutlery,
    
    /// <summary>
    /// Drinking glasses, cups, and related items.
    /// </summary>
    Glassware,
    
    /// <summary>
    /// Fabric items such as tablecloths and napkins.
    /// </summary>
    Textiles,
    
    /// <summary>
    /// Electronic kitchen appliances and devices.
    /// </summary>
    Electronics
}

/// <summary>
/// Represents the timeliness status of a delivery schedule.
/// </summary>
public enum ScheduleStatus
{
    /// <summary>
    /// Delivery is proceeding according to schedule.
    /// </summary>
    OnTime,
    
    /// <summary>
    /// Delivery is at risk of being late but not yet delayed.
    /// </summary>
    InRisk,
    
    /// <summary>
    /// Delivery is behind schedule.
    /// </summary>
    Late
}
public enum TimeUnit { MINUTE, HOUR, DAY, MONTH, YEAR }

public enum OrderInListFilterBy
{
    OrderId,
    DeliveryId,
    OrderType,
    OrderStatus,
    ScheduleStatus,   
}
public enum OrderInListSortBy
{
    OrderId,
    DeliveryId,
    OrderType,
    AirDistance,
    OrderStatus,
    ScheduleStatus,
    TimeLeft,
}

public enum CourierInListSortBy
{ 
    CourierId,
    CourierName,
    VehicleType,
    IsActive,
    TotalOrdersDeliveredInTime,
    TotalOrdersDeliveredLate,
    IdOfOrderInDelivery
}
public enum ClosedDeliveryInListSortBy
{
    DeliveryId,
    OrderId,
    OrderType,
    CourierType,
    DeliveryDistanceByCourier,
    DeliveryTotalTime,
    OrderEndStatus
}
public enum OpenOrderInListSortBy
{
    CourierId,
    OrderId,
    OrderType,
    ActualDistance,
    AirDistance,
    IsBreakable,
    ScheduleStatusNow,
    ActualTimeEstimate
}

public enum HowTheOrderIsDone
{
    Opened,
    InProgress,
    Delivered,
    RefusedToTake,
    Cancelled
}

public enum CourierFilterBy
{
    AllCouriers,
    ActiveCouriers,
    InactiveCouriers
}

