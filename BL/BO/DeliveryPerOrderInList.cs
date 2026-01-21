using Helpers;
namespace BO;

/// <summary>
/// Represents a summary of a delivery associated with an order in a list view.
/// Contains key information about the delivery, courier, and final delivery status.
/// </summary>
public class DeliveryPerOrderInList
{
    /// <summary>
    /// Unique identifier of the delivery attempt.
    /// </summary>
    public int DeliveryId { get; init; }

    /// <summary>
    /// Courier identifier if assigned; otherwise null.
    /// </summary>
    public int? CourierId { get; init; }

    /// <summary>
    /// Courier display name if available.
    /// </summary>
    public string? CourierName { get; init; }

    /// <summary>
    /// Vehicle type used for this delivery attempt.
    /// </summary>
    public VehicleType DeliveryType { get; init; }

    /// <summary>
    /// Timestamp when the courier started the delivery.
    /// </summary>
    public DateTime StartDeliverTime { get; init; }

    /// <summary>
    /// Final end status of this delivery attempt (null if delivery is still in progress).
    /// </summary>
    public DeliveryEndStatus? EndOrderStatus { get; init; }

    /// <summary>
    /// Timestamp when delivery ended (null if still in progress).
    /// </summary>
    public DateTime? EndDeliverTime { get; init; }

    public override string ToString() => this.ToStringProperty();
}
