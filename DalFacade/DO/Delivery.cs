namespace DO;

/// <summary>
/// Delivery attempt record.
///
/// A delivery connects an order to a courier and tracks the attempt life-cycle:
/// start time, optional end time, optional traveled distance, and an optional end status.
/// </summary>
/// <param name="Id">Delivery identifier (primary key). Use0 for DAL auto-generation.</param>
/// <param name="OrderId">Identifier of the order being delivered.</param>
/// <param name="CourierId">Identifier of the courier assigned to the delivery.</param>
/// <param name="shippingType">Vehicle type used for this delivery attempt.</param>
/// <param name="StartDeliveryTime">Timestamp when the delivery started.</param>
/// <param name="EndDeliveryTime">Timestamp when the delivery ended; null while in progress.</param>
/// <param name="DelvieryDistance">Traveled distance in kilometers; nullable if unknown/not computed.</param>
/// <param name="Status">End status of the attempt; null while in progress.</param>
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
    /// <summary>
    /// Parameterless ctor for serializers.
    /// Initializes with placeholder values.
    /// </summary>
    public Delivery()
        : this(0, 0, 0, VehicleType.Bike, DateTime.MinValue, null, null, OrderStatus.DeliveryFailed)
    { }
}
