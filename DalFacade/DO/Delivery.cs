namespace DO;

/// <summary>
/// Represents a delivery record in the system,
/// encapsulating all relevant delivery information such as order link, courier details,
/// vehicle type, timing, distance, and current delivery status.
/// </summary>
/// <remarks>
/// This record serves as the core entity for delivery tracking and management.
/// It connects an order to its courier and tracks progress over time.
/// </remarks>
public record class Delivery
(
    int Id,              // Unique identifier (primary key)
    int OrderId,         // ID of the order being delivered
    int CourierId,       // ID of the courier assigned to the delivery
   
    VehicleType shippingType,   // Type of vehicle used for this delivery
    DateTime StartDeliveryTime, // Time when delivery started
    DateTime? EndDeliveryTime,  // Time when delivery ended (nullable)
    double? DelvieryDistance,   // Distance covered during delivery in kilometers (nullable)

    OrderStatus? Status          // Current status of the delivery (e.g., Delivered, Failed)
)
{   
    public Delivery()
        : this(0, 0, 0, VehicleType.Bike, DateTime.MinValue, null, null, OrderStatus.DeliveryFailed)
    { }
}
