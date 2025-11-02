namespace DO;

/// <summary>
/// Represents a delivery record in the system.
/// This record class encapsulates all delivery-related information including tracking, timing, and status.
/// </summary>
public record class Delivery
(
    /// <summary>
    /// Unique identifier for the delivery instance.
    /// Serves as the primary key in the data store.
    /// </summary>
    int Id,

    /// <summary>
    /// Reference to the order being delivered.
    /// Links this delivery to a specific customer order in the system.
    /// </summary>
    int OrderId,

    /// <summary>
    /// Reference to the courier assigned to this delivery.
    /// Identifies the specific courier responsible for completing this delivery.
    /// </summary>
    int CourierId,

    /// <summary>
    /// Type of vehicle used for this delivery.
    /// Possible values:
    /// - Bike: For short-distance or urban deliveries
    /// - Motorcycle: For medium-range quick deliveries
    /// - Car: For standard deliveries
    /// - Truck: For large or bulk deliveries
    /// </summary>
    VehicleType shippingType,

    /// <summary>
    /// The date and time when the delivery process was initiated.
    /// Marks the beginning of the delivery timeline.
    /// </summary>
    DateTime StartDeliveryTime,

    /// <summary>
    /// The date and time when the delivery was completed.
    /// Nullable to accommodate ongoing or failed deliveries.
    /// </summary>
    DateTime? EndDeliveryTime,

    /// <summary>
    /// The total distance covered during the delivery process.
    /// Nullable for cases where distance tracking is not available or applicable.
    /// Measured in kilometers.
    /// </summary>
    double? DelvieryDistance,

    /// <summary>
    /// Current status of the delivery.
    /// Possible values:
    /// - Delivered: Successfully completed delivery
    /// - Cancelled: Delivery was cancelled
    /// - CustomerUnfound: Unable to locate the customer
    /// - RefusedByCustomer: Customer rejected the delivery
    /// - DeliveryFailed: Delivery failed for other reasons
    /// </summary>
    OrderStatus Status
)
{
    /// <summary>
    /// Default constructor that initializes a new delivery instance with safe default values.
    /// </summary>
    /// <remarks>
    /// Initializes with:
    /// - All numeric identifiers set to 0
    /// - Default vehicle type as Bike
    /// - Start time set to minimum possible DateTime
    /// - End time and distance set to null (undefined)
    /// - Status set to DeliveryFailed as a safe default
    /// </remarks>
    public Delivery() : this(0, 0, 0, VehicleType.Bike, DateTime.MinValue, null, null, OrderStatus.DeliveryFailed) { }
}
