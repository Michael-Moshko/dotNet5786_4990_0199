namespace Dal;
using DalApi;

/// <summary>
/// In-memory DAL implementation using static lists.
/// Automatically initializes configuration with default values on first access.
/// </summary>
sealed internal class DalList : IDal
{
    private static readonly Lazy<IDal> lazyInstance = new Lazy<IDal>(() => new DalList());
    public static IDal Instance => lazyInstance.Value;
    
    /// <summary>
    /// Static constructor ensures Config is initialized with default values
    /// when DalList is first loaded. This is critical for manager login to work.
    /// </summary>
    static DalList()
    {
        // Initialize configuration with default values including manager credentials
        // Note: We call the static Config.Reset() method directly, not through the instance property
        Dal.Config.Reset();
    }
    
    private DalList() { }

    public IOrder Order { get; } = new OrderImplementation();
    public ICourier Courier { get; } = new CourierImplementation();
    public IDelivery Delivery { get; } = new DeliveryImplementation();
    public IConfig Config { get; } = new ConfigImplementation();
    
    public void ResetDB()
    {
        Order.DeleteAll();
        Courier.DeleteAll();
        Delivery.DeleteAll();
        Config.Reset();
    }
}

