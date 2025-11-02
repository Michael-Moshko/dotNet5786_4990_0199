namespace Dal;
internal static class DataSource
{
    internal static List<DO.Courier>? s_Couriers { get; } = new();
    internal static List<DO.Order>? s_Orders { get; } = new();
    internal static List<DO.Delivery>? s_Deliveries { get; } = new();
}
