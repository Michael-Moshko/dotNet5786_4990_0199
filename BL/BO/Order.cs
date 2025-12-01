using Helpers;
namespace BO;

/// <summary>
/// Represents a customer order with complete delivery and tracking information.
/// Contains customer details, location data, scheduling information, and associated deliveries.
/// </summary>
/// <remarks>
/// This class manages the full lifecycle of an order including:
/// <list type="bullet">
/// <item><description>Customer information (name, phone, address)</description></item>
/// <item><description>Geographic data (coordinates, calculated air distance)</description></item>
/// <item><description>Order characteristics (type, weight, breakability)</description></item>
/// <item><description>Time tracking (order time, estimated/max delivery times, time remaining)</description></item>
/// <item><description>Status tracking (order status, schedule status)</description></item>
/// <item><description>Delivery history (list of all delivery attempts)</description></item>
/// </list>
/// </remarks>
public class Order
{
    /// <summary>Gets the unique identifier for this order.</summary>
    public int OrderId { get; init; }
    
    /// <summary>Gets or sets the product category for this order.</summary>
    public OrderType OrderType { get; set;}
    
    /// <summary>Gets or sets optional additional order details or special instructions.</summary>
    public string? Description { get; set; }
    
    /// <summary>Gets or sets the delivery address for this order.</summary>
    public string Address { get; set; }
    
    /// <summary>Gets or sets the latitude coordinate of the delivery location.</summary>
    public double Latitude { get; set; }
    
    /// <summary>Gets or sets the longitude coordinate of the delivery location.</summary>
    public double Longitude { get; set; }
    
    /// <summary>Gets or sets the calculated straight-line distance to the delivery location.</summary>
    public double AirDistance { get; set; }
    
    /// <summary>Gets or sets the name of the customer placing the order.</summary>
    public string CustomerName { get; set; }
    
    /// <summary>Gets or sets the contact phone number for the customer.</summary>
    public string CustomerPhone { get; set; }
    
    /// <summary>Gets or sets whether the order contains fragile items requiring special handling.</summary>
    public bool IsBreakable { get; set; }
    
    /// <summary>Gets or sets the total weight of the order in appropriate units.</summary>
    public double Weight { get; set; }
    
    /// <summary>Gets the timestamp when the order was placed.</summary>
    public DateTime OrderOpenTime { get; init; }
    
    /// <summary>Gets or sets the estimated delivery time for this order.</summary>
    public DateTime? EstimateDeliveryTime { get; set; }
    
    /// <summary>Gets or sets the maximum acceptable delivery time before the order is considered late.</summary>
    public DateTime? MaxDeliveryTime { get; set; }
    
    /// <summary>Gets or sets the current delivery outcome status of the order.</summary>
    public OrderStatus OrderStatus { get; set; }
    
    /// <summary>Gets or sets whether the order is on schedule, at risk, or late.</summary>
    public ScheduleStatus ScheduleStatus { get; set; }
    
    /// <summary>Gets or sets the time remaining until the maximum delivery time.</summary>
    public TimeSpan TimeLeft { get; set; }
    
    /// <summary>Gets or sets the collection of all delivery attempts made for this order.</summary>
    public List<DeliveryPerOrderInList>? DeliveriesOfThisOrder { get; set; }
    
    public override string ToString() => this.ToStringProperty();//to 7c part
}
