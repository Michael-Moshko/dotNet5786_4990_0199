using Helpers;
namespace BO;

/// <summary>
/// Represents a summary of a delivery associated with an order in a list view.
/// Contains key information about the delivery, courier, and final delivery status.
/// </summary>
public class DeliveryPerOrderInList
{
    public int DeliveryId { get; init; }

    public int? CourierId { get; init; }

    public string? CourierName { get; init; }

    public VehicleType DeliveryType { get; init; }

    public DateTime StartDeliverTime { get; init; }

    /// <summary>
    /// Final end status of this delivery attempt.
    /// </summary>
    public DeliveryEndStatus? EndOrderStatus { get; init; }

    public DateTime? EndDeliverTime { get; init; }

    public override string ToString() => this.ToStringProperty();
}
