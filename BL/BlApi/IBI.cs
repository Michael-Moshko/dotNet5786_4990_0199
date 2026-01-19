namespace BlApi;

/// <summary>
/// Root BL facade interface.
///
/// PL uses this interface to access feature-specific services:
/// - `Courier` for courier administration and courier self-service
/// - `Order` for order management and delivery flows
/// - `Admin` for clock/config/db initialization controls
/// </summary>
public interface IBl
{
    ICourier Courier { get; }
    IOrder Order { get; }
    IAdmin Admin { get; }
}

