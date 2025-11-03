namespace Dal;

/// <summary>
/// A static in-memory data source that holds lists of Couriers, Orders, and Deliveries.
/// This serves as the central storage for the DAL (Data Access Layer) implementations.
/// </summary>
internal static class DataSource
{
    /// <summary>
    /// The list of couriers.
    /// Nullable to indicate it could be empty or uninitialized.
    /// Initialized with an empty list.
    /// </summary>
    internal static List<DO.Courier>? s_Couriers { get; } = new();

    /// <summary>
    /// The list of orders.
    /// Nullable to indicate it could be empty or uninitialized.
    /// Initialized with an empty list.
    /// </summary>
    internal static List<DO.Order>? s_Orders { get; } = new();

    /// <summary>
    /// The list of deliveries.
    /// Nullable to indicate it could be empty or uninitialized.
    /// Initialized with an empty list.
    /// </summary>
    internal static List<DO.Delivery>? s_Deliveries { get; } = new();
}

