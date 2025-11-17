namespace Dal;
using DalApi;
sealed public class DalXml : IDal
{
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

