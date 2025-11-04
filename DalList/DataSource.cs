namespace Dal;

/// <summary>
/// A static in-memory data source that holds lists of Couriers, Orders, and Deliveries.
/// This serves as the central storage for the DAL (Data Access Layer) implementations.
/// </summary>
internal static class DataSource
{   
    internal static List<DO.Courier>? s_Couriers { get; } = new();
    internal static List<DO.Order>? s_Orders { get; } = new();  
    internal static List<DO.Delivery>? s_Deliveries { get; } = new();
}

