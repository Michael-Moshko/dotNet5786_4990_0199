namespace DalApi;

/// <summary>
/// Root DAL facade interface.
///
/// Provides typed access to entity repositories (`Order`, `Courier`, `Delivery`) and configuration (`Config`).
/// Implementations may be in-memory (list), XML-backed, etc., selected via `DalApi.Factory`.
/// </summary>
public interface IDal
{
    /// <summary>
    /// Orders repository.
    /// </summary>
    IOrder Order { get; }

    /// <summary>
    /// Couriers repository.
    /// </summary>
    ICourier Courier { get; }

    /// <summary>
    /// Deliveries repository.
    /// </summary>
    IDelivery Delivery { get; }

    /// <summary>
    /// Configuration and dynamic parameters store (clock, manager credentials, etc.).
    /// </summary>
    IConfig Config { get; }

    /// <summary>
    /// Resets the underlying DAL storage to its default/empty state.
    /// </summary>
    void ResetDB();
}

