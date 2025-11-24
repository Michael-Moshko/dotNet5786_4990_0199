namespace Dal;
using DalApi;
sealed public class DalXml : IDal
{
    private static readonly Lazy<IDal> lazyInstance = new(() => new DalXml());
    public static IDal Instance => lazyInstance.Value;
    private DalXml() { }
    public ICourier Courier { get; } = new CourierImplementation();
    public IConfig Config { get; } = new ConfigImplementation();
    public IOrder Order { get; } = new OrderImplementation();
    public IDelivery Delivery { get; } = new DeliveryImplementation();

    public void ResetDB()
    {
        Courier.DeleteAll();
        Delivery.DeleteAll();
        Order.DeleteAll();
        Config.Reset();
    }
}

