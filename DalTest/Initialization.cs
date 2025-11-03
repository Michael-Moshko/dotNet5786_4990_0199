namespace DalTest;
using DalApi;
using DO;


/// <summary>
/// Static class responsible for initializing test data in the DAL layer.
/// Provides functionality to create sample data for couriers, orders, deliveries, and system configuration.
/// </summary>
public static class Initialization
{
    private static IConfig? s_dalConfig;
    private static ICourier? s_dalCourier;
    private static IOrder? s_dalOrder;
    private static IDelivery? s_dalDelivery;

    private static readonly Random s_rand = new();

    /// <summary>
    /// Initializes the system with test data by populating all data repositories.
    /// </summary>
    /// <param name="config">Configuration data access interface</param>
    /// <param name="courier">Courier data access interface</param>
    /// <param name="delivery">Delivery data access interface</param>
    /// <param name="order">Order data access interface</param>
    /// <exception cref="NullReferenceException">Thrown when any of the DAL interfaces is null</exception>
    public static void Do(IConfig? config, ICourier? courier, IDelivery? delivery, IOrder? order)
    {
        // Assignments + null checks
        s_dalConfig = config ?? throw new NullReferenceException("DAL object can not be null!");
        s_dalCourier = courier ?? throw new NullReferenceException("DAL object can not be null!");
        s_dalDelivery = delivery ?? throw new NullReferenceException("DAL object can not be null!");
        s_dalOrder = order ?? throw new NullReferenceException("DAL object can not be null!");

        Console.WriteLine("Reset Configuration values and List values...");

        // Reset configuration and lists
        s_dalConfig.Reset();       // Use system clock according to requirements
        s_dalCourier.DeleteAll();
        s_dalOrder.DeleteAll();
        s_dalDelivery.DeleteAll();

        Console.WriteLine("Initializing Config...");
        createConfig();

        Console.WriteLine("Initializing Couriers list ...");
        createCouriers();

        Console.WriteLine("Initializing Orders list ...");
        createOrders();

        Console.WriteLine("Initializing Deliveries list ...");
        createDeliveries();

        Console.WriteLine("Initialization completed.");
    }

    /// <summary>
    /// Gets the current system time from the configuration.
    /// </summary>
    private static DateTime Now => s_dalConfig!.Clock;

    /// <summary>
    /// Generates a random integer between two values (inclusive).
    /// </summary>
    /// <param name="a">Minimum value</param>
    /// <param name="b">Maximum value</param>
    /// <returns>Random integer between a and b (inclusive)</returns>
    private static int NextInt(int a, int b) => s_rand.Next(a, b + 1);

    /// <summary>
    /// Generates a random DateTime between two dates.
    /// </summary>
    /// <param name="from">Start date</param>
    /// <param name="to">End date</param>
    /// <returns>Random DateTime between the specified dates</returns>
    private static DateTime Between(DateTime from, DateTime to)
    {
        if (to < from) (from, to) = (to, from);
        int mins = (int)(to - from).TotalMinutes;
        return from.AddMinutes(s_rand.Next(Math.Max(1, mins)));
    }

    /// <summary>
    /// Initializes system configuration with default values.
    /// </summary>
    private static void createConfig()
    {
        s_dalConfig!.ManagerId = 1;
        s_dalConfig.ManagerPassword = "admin";
        s_dalConfig.CompanyAddress = "Herzl 12, Tel Aviv";
        s_dalConfig.Latitude = 32.0853;
        s_dalConfig.Longitude = 34.7818;

        s_dalConfig.MaxAirDistanceKm = 50;
        s_dalConfig.CarAverageSpeedKmh = 60;
        s_dalConfig.MotorcycleAverageSpeedKmh = 45;
        s_dalConfig.BicycleAverageSpeedKmh = 20;
        s_dalConfig.TruckAverageSpeedKmh = 80;

        s_dalConfig.MaxSupplyRange = TimeSpan.FromHours(3);
        s_dalConfig.RiskRange = TimeSpan.FromHours(2);
        s_dalConfig.InactivityRange = TimeSpan.FromHours(6);

        s_dalConfig.Clock = DateTime.Now;
    }

    /// <summary>
    /// Creates sample courier data with random but realistic values.
    /// Generates unique IDs and ensures no duplicates exist.
    /// </summary>
    private static void createCouriers()
    {
        string[] names =
        {
            "Avi Levi","Dana Cohen","Moshe Azulay","Haim Mizrahi","Yair Ben David",
            "Roi Shachar","Lior Peretz","Eli Ashkenazi","Itai Hadad","Omer Natan"
        };
        string[] phones =
        {
            "050-1234567","050-7654321","050-9999999","052-1111111","052-2222222",
            "052-3333333","053-4444444","053-5555555","054-6666666","054-7777777"
        };
        var vehicles = new[] { VehicleType.Bike, VehicleType.Motorcycle, VehicleType.Car, VehicleType.Truck };

        for (int i = 0; i < names.Length; i++)
        {
            int id;
            do { id = NextInt(10_000, 99_999); } while (s_dalCourier!.Read(id) != null);

            var startWork = Between(new DateTime(Now.Year - 3, 1, 1), Now.AddDays(-7));
            var courier = new Courier(
                Id: id,
                FullName: names[i],
                PhoneNumber: phones[i],
                Email: $"{names[i].Replace(" ", ".").ToLower()}@courier.com",
                CourierType: vehicles[s_rand.Next(vehicles.Length)],
                StartWorkTime: startWork,
                MaxDistance: NextInt(8, 40),
                IsActive: true
            )
            { Password = $"pw{id % 1000:000}" };

            s_dalCourier.Create(courier);
        }
    }

    /// <summary>
    /// Creates sample order data with auto-generated IDs.
    /// Generates realistic addresses and order details.
    /// </summary>
    private static void createOrders()
    {
        string[] streets = { "Herzl", "Allenby", "Ben Gurion", "Jabotinsky", "Begin", "Ibn Gabirol" };
        string[] cities = { "Tel Aviv", "Ramat Gan", "Jerusalem", "Holon", "Rishon LeZion", "Givatayim" };
        var types = new[] { OrderType.Pots, OrderType.Pans, OrderType.Cutlery, OrderType.Glassware, OrderType.Textiles, OrderType.Electronics };

        for (int i = 0; i < 20; i++)
        {
            var addr = $"{streets[s_rand.Next(streets.Length)]} {NextInt(1, 120)}, {cities[s_rand.Next(cities.Length)]}";
            var placed = Between(Now.AddDays(-14), Now);

            var order = new Order(
                Id: 0,
                OrderType: types[s_rand.Next(types.Length)],
                Address: addr,
                Latitude: 31.5 + s_rand.NextDouble(),
                Longitude: 34.5 + s_rand.NextDouble(),
                CustomerName: $"Cust {i + 1}",
                CustomerPhone: $"05{NextInt(0, 9)}-{NextInt(1000000, 9999999)}",
                IsBreakable: s_rand.Next(100) < 30,
                OrderTime: placed,
                Description: null
            );

            s_dalOrder!.Create(order);
        }
    }

    /// <summary>
    /// Creates sample delivery data linking orders with couriers.
    /// Generates realistic delivery scenarios including successful and failed deliveries.
    /// </summary>
    private static void createDeliveries()
    {
        List<Courier> couriers = s_dalCourier!.ReadAll();
        List<Order> orders = s_dalOrder!.ReadAll();
        if (couriers.Count == 0 || orders.Count == 0) return;

        foreach (var o in orders)
        {
            if (s_rand.Next(100) >= 60) continue;

            var c = couriers[s_rand.Next(couriers.Count)];
            var start = Between(o.OrderTime, Now);

            DateTime? end = null;
            double? distance = null;

            var statuses = new[]
            {
                OrderStatus.Delivered, OrderStatus.CustomerUnfound,
                OrderStatus.RefusedByCustomer, OrderStatus.DeliveryFailed, OrderStatus.Cancelled
            };

            var status = statuses[s_rand.Next(statuses.Length)];
            if (status == OrderStatus.Delivered)
            {
                end = Between(start.AddMinutes(15), start.AddHours(3));
                distance = Math.Round(2 + s_rand.NextDouble() * 25, 1);
            }

            var d = new Delivery(
                Id: 0,
                OrderId: o.Id,
                CourierId: c.Id,
                shippingType: c.CourierType,
                StartDeliveryTime: start,
                EndDeliveryTime: end,
                DelvieryDistance: distance,
                Status: status
            );

            s_dalDelivery!.Create(d);
        }
    }
}
