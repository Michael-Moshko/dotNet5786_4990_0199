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
    // === Identification & Relationships ===
    int Id,              // Unique identifier (primary key)
    int OrderId,         // ID of the order being delivered
    int CourierId,       // ID of the courier assigned to the delivery

    // === Delivery Details ===
    VehicleType shippingType,   // Type of vehicle used for this delivery
    DateTime StartDeliveryTime, // Time when delivery started
    DateTime? EndDeliveryTime,  // Time when delivery ended (nullable)
    double? DelvieryDistance,   // Distance covered during delivery in kilometers (nullable)

    // === Delivery Status ===
    OrderStatus Status          // Current status of the delivery (e.g., Delivered, Failed)
)
{
    /// <summary>
    /// Initializes a new instance of <see cref="Delivery"/> with safe default values.
    /// </summary>
    /// <remarks>
    /// Default values:
    /// <list type="bullet">
    /// <item><description>All numeric identifiers = 0</description></item>
    /// <item><description>Vehicle type = Bike</description></item>
    /// <item><description>StartDeliveryTime = <see cref="DateTime.MinValue"/></description></item>
    /// <item><description>EndDeliveryTime = null</description></item>
    /// <item><description>DelvieryDistance = null</description></item>
    /// <item><description>Status = <see cref="OrderStatus.DeliveryFailed"/></description></item>
    /// </list>
    /// </remarks>
    public Delivery()
        : this(0, 0, 0, VehicleType.Bike, DateTime.MinValue, null, null, OrderStatus.DeliveryFailed)
    { }
}
