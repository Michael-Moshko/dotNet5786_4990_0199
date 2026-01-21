namespace BlImplementation;
using BlApi;

/// <summary>
/// Concrete implementation of the BL facade (`BlApi.IBl`).
//
/// This class is the BL composition root: it wires together the feature-level
/// implementations (`ICourier`, `IOrder`, `IAdmin`).
/// </summary>
internal class Bl : IBl
{
    // Stateless implementations are created once and reused.
    public ICourier Courier { get; } = new CourierImplementation();
    public IOrder Order { get; } = new OrderImplementation();
    public IAdmin Admin { get; } = new AdminImplementation();
}
