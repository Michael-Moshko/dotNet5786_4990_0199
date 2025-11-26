using Helpers;
namespace BO;

public class DeliveryPerOrderInList
{
    public int DeliveryId { get; init; }
    public int CourierId { get; init; }
    public string CourierName { get; init; }
    public VehicleType DeliveryType { get; init; }
    public DateTime StartDeliverTime { get; init; }
    public OrderStatus EndOrderStatus { get; init; }
    public DateTime EndDeliverTime { get; init; }

    //public override string ToString() => this.ToStringProperty();//to 7c part
}
