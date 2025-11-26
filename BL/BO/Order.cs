using Helpers;
namespace BO;

public class Order
{
    public int Id { get; init; }
    public OrderType OrderType { get; set;}
    public string? Description { get; set; }
    public string Address { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double AirDistance { get; set; }
    public string CustomerName { get; set; }
    public string CustomerPhone { get; set; }
    public bool IsBreakable { get; set; }
    public double Weight { get; set; }
    public DateTime OrderTime { get; init; }
    public DateTime? EstimateDeliveryTime { get; set; }
    public DateTime? MaxDelivertTime { get; set; }
    public OrderStatus OrderStatus { get; set; }
    public ScheduleStatus ScheduleStatus { get; set; }
    public TimeSpan TimeLeft { get; set; }
    public List<DeliveryPerOrderInList> Deliveries { get; set; }
    //public override string ToString() => this.ToStringProperty();//to 7c part
}
