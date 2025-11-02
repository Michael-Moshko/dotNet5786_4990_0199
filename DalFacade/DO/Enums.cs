namespace DO;

/// <summary>
/// Defines the types of vehicles available for delivery operations.
/// Used to specify the mode of transport assigned to couriers.
/// </summary>
public enum VehicleType
{
    /// <summary>Small delivery vehicle suitable for light packages</summary>
    Bike,
    /// <summary>Medium-speed vehicle for moderate-sized deliveries</summary>
    Motorcycle,
    /// <summary>Standard vehicle for larger deliveries</summary>
    Car,
    /// <summary>Large capacity vehicle for bulk deliveries</summary>
    Truck
}

/// <summary>
/// Represents the possible states of an order's delivery attempt.
/// Used to track the final outcome of delivery operations.
/// </summary>
public enum OrderStatus
{
    /// <summary>Order was successfully delivered to the customer</summary>
    Delivered,
    /// <summary>Order was cancelled before delivery completion</summary>
    Cancelled,
    /// <summary>Customer could not be located at the delivery address</summary>
    CustomerUnfound,
    /// <summary>Customer was present but refused to accept the delivery</summary>
    RefusedByCustomer,
    /// <summary>Delivery attempt failed due to other circumstances</summary>
    DeliveryFailed,
}

/// <summary>
/// Categorizes the types of items available for ordering in the system.
/// Used to classify orders and determine appropriate handling requirements.
/// </summary>
public enum OrderType
{
    /// <summary>Cooking vessels for stovetop use</summary>
    Pots,
    /// <summary>Flat cooking vessels with handles</summary>
    Pans,
    /// <summary>Eating and serving utensils</summary>
    Cutlery,
    /// <summary>Drinking vessels and decorative glass items</summary>
    Glassware,
    /// <summary>Fabric-based household items</summary>
    Textiles,
    /// <summary>Electronic devices and appliances</summary>
    Electronics
}