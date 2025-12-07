using Helpers;
using System.Transactions;
namespace BO;

/// <summary>
/// Represents an order currently being delivered with tracking details.
/// Contains comprehensive information about the order, delivery courier, and schedule status.
/// </summary>
/// <remarks>
/// Tracks:
/// <list type="bullet">
/// <item><description>Order details (ID, type, weight, address, documentation)</description></item>
/// <item><description>Delivery information (courier name/phone, distances)</description></item>
/// <item><description>Time tracking (open, start, estimated, longest delivery times)</description></item>
/// <item><description>Status monitoring (order status, schedule status, time remaining)</description></item>
/// </list>
/// </remarks>
public class OrderInProgress
{
    /// <summary>Gets or sets the unique identifier for the delivery.</summary>
    public int DeliveryId { get; set; }
    
    /// <summary>Gets or sets the unique identifier for the order.</summary>
    public int OrderId { get; set; }
    
    /// <summary>Gets or sets the category of products in this order.</summary>
    public OrderType OrderType { get; set; }
    
    /// <summary>Gets or sets optional documentation or notes about the order.</summary>
    public string? OrderDocumentation { get; set; }
    
    /// <summary>Gets or sets the delivery destination address.</summary>
    public string OrderAddress { get; set; }
    
    /// <summary>Gets or sets the total weight of the order in appropriate units.</summary>
    public double OrderWeight { get; set; }
    
    /// <summary>Gets or sets whether the order contains fragile items requiring careful handling.</summary>
    public bool IsOrderBreakable { get; set; }
    
    /// <summary>Gets or sets the straight-line distance to the delivery location.</summary>
    public double DeliveryAirDistance { get; set; }
    
    /// <summary>Gets or sets the actual route distance the courier will travel.</summary>
    public double DeliveryDistanceByCourier { get; set; }
    
    /// <summary>Gets or sets the name of the courier delivering this order.</summary>
    public string DeliverName { get; set; }
    
    /// <summary>Gets or sets the contact phone number of the courier.</summary>
    public string DeliverPhone { get; set; }
    
    /// <summary>Gets or sets when the order was initially opened/created.</summary>
    public DateTime OrderOpenTime { get; set; }
    
    /// <summary>Gets or sets when the courier started the delivery.</summary>
    public DateTime StartDeliverTime { get; set; }
    
    /// <summary>Gets or sets the estimated time of delivery completion.</summary>
    public DateTime EstimatedDeliveryTime { get; set; }
    
    /// <summary>Gets or sets the maximum acceptable delivery completion time.</summary>
    public DateTime LongestDeliveryTime { get; set; }
    
    /// <summary>Gets or sets the current outcome status of the order.</summary>
    public HowTheOrderIsDone OrderStatusNow { get; set; }
    
    /// <summary>Gets or sets whether the delivery is on schedule, at risk, or late.</summary>
    public ScheduleStatus ScheduleStatusNow { get; set; }
    
    /// <summary>Gets or sets the remaining time until the delivery deadline.</summary>
    public TimeSpan HowManyTimeStays { get; set; }

    public override string ToString() => this.ToStringProperty();//to 7c part

}
