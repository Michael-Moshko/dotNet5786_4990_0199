using Helpers;
namespace BO;

/// <summary>
/// Represents a summary of a delivery associated with an order in a list view.
/// Contains key information about the delivery, courier, and final order status.
/// </summary>
/// <remarks>
/// This class is typically used in list displays to show delivery information
/// without loading full delivery details. It includes the courier assignment,
/// vehicle type used, delivery timeline, and the final status of the order.
/// </remarks>
public class DeliveryPerOrderInList
{
    /// <summary>
    /// Gets the unique identifier for the delivery.
    /// </summary>
    public int DeliveryId { get; init; }
    
    /// <summary>
    /// Gets the unique identifier for the assigned courier.
    /// </summary>
    public int? CourierId { get; init; }
    
    /// <summary>
    /// Gets the name of the courier assigned to this delivery.
    /// </summary>
    public string? CourierName { get; init; }
    
    /// <summary>
    /// Gets the type of vehicle used for this delivery.
    /// </summary>
    public VehicleType DeliveryType { get; init; }
    
    /// <summary>
    /// Gets the date and time when the delivery was started.
    /// </summary>
    public DateTime StartDeliverTime { get; init; }
    
    /// <summary>
    /// Gets the final status of the order after delivery attempt.
    /// </summary>
    public OrderStatus? EndOrderStatus { get; init; }
    
    /// <summary>
    /// Gets the date and time when the delivery was completed or ended.
    /// </summary>
    public DateTime? EndDeliverTime { get; init; }

    public override string ToString() => this.ToStringProperty();//to 7c part
}
