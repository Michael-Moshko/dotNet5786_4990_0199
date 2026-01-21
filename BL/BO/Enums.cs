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
/// Represents the user-facing lifecycle status of an order.
/// </summary>
public enum OrderStatus
{
    /// <summary>Order has been placed but not yet assigned to a courier.</summary>
    Open,

    /// <summary>Order is currently being handled by a courier.</summary>
    InTreatment,

    /// <summary>Order was cancelled.</summary>
    Cancelled,

    /// <summary>Order was successfully delivered.</summary>
    Delivered,

    /// <summary>Customer refused to accept the delivery.</summary>
    RefusedByCustomer
}

/// <summary>
/// Represents end statuses of a delivery attempt.
/// (DAL supports additional end statuses that do not necessarily close the order.)
/// </summary>
public enum DeliveryEndStatus
{
    Delivered,
    Cancelled,
    CustomerUnfound,
    RefusedByCustomer,
    DeliveryFailed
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

public enum TimeUnit
{
    /// <summary>Advance clock by one minute.</summary>
    MINUTE,
    /// <summary>Advance clock by one hour.</summary>
    HOUR,
    /// <summary>Advance clock by one day.</summary>
    DAY,
    /// <summary>Advance clock by one month.</summary>
    MONTH,
    /// <summary>Advance clock by one year.</summary>
    YEAR
}

/// <summary>
/// Filter keys supported by the order list screen.
/// Each key expects a different `filterValue` type in `GetOrdersList`.
/// </summary>
public enum OrderInListFilterBy
{
    OrderId,
    DeliveryId,
    OrderType,
    OrderStatus,
    ScheduleStatus,
}

/// <summary>
/// Sort keys supported by the order list screen.
/// </summary>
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

/// <summary>
/// Sort keys supported by courier list screen.
/// </summary>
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

/// <summary>
/// Sort keys for closed deliveries (courier history) screen.
/// </summary>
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

/// <summary>
/// Sort keys for open orders selection screen (courier pick order).
/// </summary>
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

/// <summary>
/// Courier-facing lifecycle state of an order.
/// (This is a simplified status used in courier view models.)
/// </summary>
public enum HowTheOrderIsDone
{
    Opened,
    InProgress,
    Delivered,
    RefusedToTake,
    Cancelled
}

/// <summary>
/// Filters used by courier list to show all/active/inactive.
/// </summary>
public enum CourierFilterBy
{
    AllCouriers,
    ActiveCouriers,
    InactiveCouriers
}

