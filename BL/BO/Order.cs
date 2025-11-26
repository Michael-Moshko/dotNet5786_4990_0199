using Helpers;
namespace BO;

public class Order
{
    public int Id { get; init; }
    public int CustomerId { get; set; }
    public int? CourierId { get; set; }
    public DateTime OrderDate { get; init; }
    public DateTime? DeliveryDate { get; set; }
    public OrderStatus Status { get; set; }
    public double TotalPrice { get; set; }
    public string? DeliveryAddress { get; set; }
    //public override string ToString() => this.ToStringProperty();//to 7c part
}
