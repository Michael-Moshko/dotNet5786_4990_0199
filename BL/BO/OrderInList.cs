using Helpers;

namespace BO;

internal class OrderInList
{
    public int? DeliveryId { get; init; }
    public int OrderId { get; init; }
    public OrderType OrderType { get; init; }
    public double AirDistance { get; init; }
    public OrderStatus OrderStatus { get; init; }
    public ScheduleStatus ScheduleStatus { get; init; }
    public TimeSpan TimeLeft { get; init; }
    public TimeSpan CompletionTime { get; init; }
    public int NumberOfOrders { get; init; }
}
