using Helpers;

namespace BO;

/// <summary>
/// Represents a summary view of an order within a list context.
/// Contains essential order information including delivery tracking, timing metrics, and status indicators.
/// </summary>
public class OrderInList
{
    /// <summary>
    /// Gets the unique identifier of the delivery associated with this order, if assigned.
    /// </summary>
    public int? DeliveryId { get; init; }
    
    /// <summary>
    /// Gets the unique identifier of the order.
    /// </summary>
    public int OrderId { get; init; }
    
    /// <summary>
    /// Gets the product category of the order.
    /// </summary>
    public OrderType OrderType { get; init; }
    
    /// <summary>
    /// Gets the direct distance (in appropriate units) to the delivery destination.
    /// </summary>
    public double AirDistance { get; init; }
    
    /// <summary>
    /// Gets the current delivery outcome status of the order.
    /// </summary>
    public OrderStatus OrderStatus { get; init; }
    
    /// <summary>
    /// Gets the schedule adherence status indicating if the order is on time, at risk, or late.
    /// </summary>
    public ScheduleStatus ScheduleStatus { get; init; }
    
    /// <summary>
    /// Gets the remaining time until the expected delivery deadline.
    /// </summary>
    public TimeSpan TimeLeft { get; init; }
    
    /// <summary>
    /// Gets the total time taken or expected to complete the order.
    /// </summary>
    public TimeSpan CompletionTime { get; init; }
    
    /// <summary>
    /// Gets the count of orders associated with this delivery or batch.
    /// </summary>
    public int NumberOfOrders { get; init; }

    public override string ToString() => this.ToStringProperty();//to 7c part

}
