using Helpers;

namespace BO;

/// <summary>
/// Represents a summarized record of a completed delivery for listing purposes.
/// Provides key identifiers, delivery metrics, and final order status.
/// </summary>
public class ClosedDeliveryInList
{
    /// <summary>
    /// Unique identifier of the delivery.
    /// </summary>
    public int DeliveryId { get; set; }

    /// <summary>
    /// Unique identifier of the related order.
    /// </summary>
    public int OrderId { get; set; }

    /// <summary>
    /// Type/category of the ordered products.
    /// </summary>
    public OrderType OrderType { get; set; }

    /// <summary>
    /// Final delivery address of the order.
    /// </summary>
    public string OrderAddress { get; set; }

    /// <summary>
    /// Vehicle type used by the courier for the delivery.
    /// </summary>
    public VehicleType CourierType { get; set; }

    /// <summary>
    /// Distance traveled by the courier to complete the delivery (in km), if available.
    /// </summary>
    public double? DeliveryDistanceByCourier { get; set; }

    /// <summary>
    /// Total elapsed time from pickup to delivery completion.
    /// </summary>
    public TimeSpan DeliveryTotalTime { get; set; }

    /// <summary>
    /// Final status of the delivery attempt.
    /// </summary>
    public DeliveryEndStatus OrderEndStatus { get; set; }

    public override string ToString() => this.ToStringProperty();//to7c part
}
