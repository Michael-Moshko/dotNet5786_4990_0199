using Helpers;
using System.Transactions;
namespace BO;

public class OrderInProgress
{
    public int DeliveryId { get; set; }
    public int OrderId { get; set; }
    public OrderType OrderType { get; set; }
    public string? OrderDocumentation { get; set; }
    public string OrderAdress { get; set; } 
    public double OrderWeight { get; set; }
    public bool IsOrderBreakable { get; set; }
    public double DeliveryAirDistance { get; set; }
    public double DeliveryDistanceByCourier { get; set; }
    public string DeliverName { get; set; }
    public string DeliverPhone { get; set; }
    public DateTime OrderOpenTime { get; set; }
    public DateTime StartDeliverTime { get; set; }
    public DateTime EstimatedDeliveryTime { get; set; }
    public DateTime LongestDeliveryTime { get; set; }
    public OrderStatus OrderStatusNow { get; set; }




    }
