using Helpers;

namespace BO;

/// <summary>
/// Represents a simplified view of an open order for listing and scheduling.
/// Contains delivery, timing, and assignment details used by planners and dashboards.
/// </summary>
public class OpenOrderInList
{
    /// <summary>
    /// Assigned courier identifier if already allocated; otherwise <c>null</c>.
    /// </summary>
    public int? CourierId { get; set; }

    /// <summary>
    /// Unique identifier of the order.
    /// </summary>
    public int OrderId { get; set; }

    /// <summary>
    /// Product category of the order contents.
    /// </summary>
    public OrderType OrderType { get; set; }

    /// <summary>
    /// Total weight of the order in kilograms.
    /// </summary>
    public double Weight { get; set; }

    /// <summary>
    /// Indicates whether the order contains fragile items requiring careful handling.
    /// </summary>
    public bool IsBreakable { get; set; }

    /// <summary>
    /// Destination address for delivery.
    /// </summary>
    public string DeliveryAddress { get; set; }

    /// <summary>
    /// Straight-line (air) distance to the delivery address in kilometers.
    /// </summary>
    public double DeliveryAirDistance { get; set; }

    /// <summary>
    /// Estimated or measured route distance by the assigned courier in kilometers; <c>null</c> if unknown.
    /// </summary>
    public double? DeliveryDistanceByCourier { get; set; }

    /// <summary>
    /// Current estimated time to complete delivery; <c>null</c> if not computed.
    /// </summary>
    public TimeSpan? ActualTimeEstimate { get; set; }

    /// <summary>
    /// Current schedule status relative to planned delivery time.
    /// </summary>
    public ScheduleStatus ScheduleStatusNow { get; set; }

    /// <summary>
    /// Remaining time window until the delivery deadline.
    /// </summary>
    public TimeSpan HowManyTimeLeft { get; set; }

    /// <summary>
    /// The latest acceptable delivery time (deadline) for the order.
    /// </summary>
    public DateTime LongestDeliveryTime { get; set; }

    public override string ToString() => this.ToStringProperty();//to 7c part

}
