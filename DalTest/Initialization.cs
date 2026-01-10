namespace DalTest;
using DalApi;
using DO;
using Dal;

public static class Initialization
{
    private static IDal? s_dal;
    private static readonly Random s_rand = new();

    private const int MIN_ID = 200_000_000;
    private const int MAX_ID = 400_000_000;

    private static double ShopLatitude = 31.7761;
    private static double ShopLongitude = 35.2110;

    // How many entities to generate (tweak as needed)
    private const int OrdersToGenerate = 60;

    public static void Do()
    {
        s_dal = DalApi.Factory.Get;
        s_dal.ResetDB();

        createCouriers();
        createOrders();
        createDeliveries();
    }

    private static void createOrders()
    {
        int id = 0; //0 => auto-id in DAL

        string[] descriptions = new[]
        {
            "Pots:5",          // Delivery: Car
            "Cutlery:3",       // Delivery: Bike
            "Electronics:2",   // Delivery: Car
            "Glassware:7",     // Delivery: Truck
            "Textiles:10",     // Delivery: Motorcycle
            "Pans:4",          // Delivery: Car
            "Cutlery:6",       // Delivery: Bike
            "Electronics:1",   // Delivery: Motorcycle
            "Glassware:8",     // Delivery: Truck
            "Textiles:5",      // Delivery: Bike
            "Pots:3",          // Delivery: Car
            "Cutlery:2",       // Delivery: Bike
            "Electronics:4",   // Delivery: Car
            "Glassware:6",     // Delivery: Truck
            "Textiles:7",      // Delivery: Motorcycle
            "Pans:5",          // Delivery: Car
            "Cutlery:1",       // Delivery: Bike
            "Electronics:3",   // Delivery: Motorcycle
            "Glassware:9",     // Delivery: Truck
            "Textiles:2",      // Delivery: Bike
            "Pots:6",          // Delivery: Car
            "Cutlery:5",       // Delivery: Bike
            "Electronics:2",   // Delivery: Car
            "Glassware:4",     // Delivery: Truck
            "Textiles:3",      // Delivery: Motorcycle
            "Pans:8",          // Delivery: Car
            "Cutlery:7",       // Delivery: Bike
            "Electronics:5",   // Delivery: Car
            "Glassware:6",     // Delivery: Truck
            "Textiles:4",      // Delivery: Motorcycle
            "Pots:9",          // Delivery: Car
            "Cutlery:2",       // Delivery: Bike
            "Electronics:6",   // Delivery: Car
            "Glassware:5",     // Delivery: Truck
            "Textiles:8",      // Delivery: Motorcycle
            "Pans:3",          // Delivery: Car
            "Cutlery:4",       // Delivery: Bike
            "Electronics:1",   // Delivery: Motorcycle
            "Glassware:7",     // Delivery: Truck
            "Textiles:6",      // Delivery: Bike
            "Pots:2",          // Delivery: Car
            "Cutlery:3",       // Delivery: Bike
            "Electronics:4",   // Delivery: Car
            "Glassware:8",     // Delivery: Truck
            "Textiles:5",      // Delivery: Motorcycle
            "Pans:6",          // Delivery: Car
            "Cutlery:2",       // Delivery: Bike
            "Electronics:3",   // Delivery: Motorcycle
            "Glassware:5",     // Delivery: Truck
            "Textiles:4",      // Delivery: Bike           
        };

        string[] fullNames = new[]
        {
            "Itay Azul","Noam Shaked","Elior Shafir","Tamar Malka","Yonah Dayan",
            "Hila Peretz","Ori Tal","Shani Barak","Gal Ben-David","Maya Cohen",
            "Erez Shalev","Noga Ben-Ami","Lior Amir","Roni Katz","Yaara Levi",
            "Alon Mizrahi","Nava Regev","Shachar Baruch","Eitan Rahamim","Dafna Azulay",
            "Yotam Harel","Michal Biton","Tal Sela","Yonatan Elkayam","Avigail Rosen",
            "Oren Alon","Liat Shimon","Rami Avraham","Shira Benami","Ariel Peretz",
            "Eden Regev","Amir Katz","Tali Harel","Yonatan Sela","Liat Rahamim",
            "Rami Cohen","Yael Levi","Jonathan Mizrahi","Noa Biton","Eitan Peretz",
            "Lior Azulay","Shira Barak","Ariel Tal","Omer Ben-David","Yaakov Malka",
            "Eden Harel","Amir Shafir","Tali Dayan","Yonatan Cohen","Liat Levi",
            "Rami Mizrahi","Yael Biton","Jonathan Peretz","Noa Azulay","Eitan Barak",
            "Lior Tal","Shira Ben-David","Ariel Malka","Omer Harel","Yaakov Shafir"
        };

        string[] phoneNumbers = new[]
        {
            "051-1112233","051-2223344","051-3334455","051-4445566","051-5556677",
            "051-6667788","051-7778899","051-8889900","051-9990011","051-1011122",
            "051-1213141","051-1314151","051-1415161","051-1516171","051-1617181",
            "051-1718191","051-1819201","051-1920212","051-2021222","051-2122232",
            "051-2223242","051-2324252","051-2425262","051-2526272","051-2627282",
            "051-2728292","051-2829302","051-2930312","051-3031322","051-3132332",
            "051-3233342","051-3334352","051-3435362","051-3536372","051-3637382",
            "051-3738392","051-3839402","051-3940412","051-4041422","051-4142432",
            "051-4243442","051-4344452","051-4445462","051-4546472","051-4647482",
            "051-4748492","051-4849502","051-4950512","051-5051522","051-5152532",
            "051-5253542","051-5354552","051-5455562","051-5556572","051-5657582",
            "051-5758592","051-5859602","051-5960612","051-6061622","051-6162632"
        };

        string[] addresses = new[]
        {
            "King George Street 45, Jerusalem, Israel",
            "Jaffa Street 120, Jerusalem, Israel",
            "Ben Yehuda Street 18, Jerusalem, Israel",
            "Hillel Street 22, Jerusalem, Israel",
            "Yirmiyahu Street 80, Jerusalem, Israel",
            "Agripas Street 64, Jerusalem, Israel",
            "Rav Kook Street 11, Jerusalem, Israel",
            "Herzl Boulevard 15, Jerusalem, Israel",
            "Shmuel Hanavi Street 90, Jerusalem, Israel",
            "Kiryat Moshe Street 33, Jerusalem, Israel",
            "Emek Refaim Street 43, Jerusalem, Israel",
            "Rachel Imenu Street 29, Jerusalem, Israel",
            "Beit Hadfus Street 8, Jerusalem, Israel",
            "Malchei Israel Street 55, Jerusalem, Israel",
            "Jabotinsky Street 14, Jerusalem, Israel",
            "David Yellin Street 72, Jerusalem, Israel",
            "Bezalel Street 26, Jerusalem, Israel",
            "Shivtei Israel Street 12, Jerusalem, Israel",
            "Straus Street 66, Jerusalem, Israel",
            "HaPalmach Street 10, Jerusalem, Israel",
            "Ben Gurion Boulevard 9, Modi'in, Israel",
            "Menachem Begin Street 44, Modi'in, Israel",
            "Emek HaEla Street 15, Modi'in, Israel",
            "Yigal Alon Street 32, Modi'in, Israel",
            "Herzl Street 23, Beit Shemesh, Israel",
            "Ramat Beit Shemesh Street 40, Beit Shemesh, Israel",
            "HaDekel Street 12, Beit Shemesh, Israel",
            "Sderot HaHistadrut 58, Beit Shemesh, Israel",
            "Yitzhak Rabin Boulevard 77, Beit Shemesh, Israel",
            "HaZayit Street 19, Mevaseret Zion, Israel",
            "HaTzabar Street 4, Mevaseret Zion, Israel",
            "HaGefen Street 28, Mevaseret Zion, Israel",
            "Yehuda Street 15, Ma'ale Adumim, Israel",
            "HaTavor Street 33, Ma'ale Adumim, Israel",
            "Herzl Street 50, Ma'ale Adumim, Israel",
            "HaZait Street 6, Ma'ale Adumim, Israel",
            "HaDekel Street 17, Ramla, Israel",
            "Sderot Herzl 88, Ramla, Israel",
            "HaShalom Street 22, Ramla, Israel",
            "Yehuda HaMaccabi Street 36, Lod, Israel",
            "HaBanim Street 12, Lod, Israel",
            "Hertzel Street 19, Lod, Israel",
            "Ben Gurion Boulevard 50, Tel Aviv, Israel",
            "Dizengoff Street 100, Tel Aviv, Israel",
            "Rothschild Boulevard 27, Tel Aviv, Israel",
            "Ibn Gabirol Street 140, Tel Aviv, Israel",
            "Arlozorov Street 35, Tel Aviv, Israel",
            "HaYarkon Street 72, Tel Aviv, Israel",
            "HaHashmonaim Street 91, Tel Aviv, Israel",
            "Ben Yehuda Street 180, Tel Aviv, Israel",
            "Weizmann Street 15, Ramat Gan, Israel",
            "Jabotinsky Street 94, Ramat Gan, Israel",
            "Bialik Street 66, Ramat Gan, Israel",
            "Herzl Street 34, Rehovot, Israel",
            "Herzl Street 78, Rishon LeZion, Israel",
            "Sokolov Street 41, Holon, Israel",
            "Ben Gurion Boulevard 12, Petah Tikva, Israel",
            "HaHistadrut Street 55, Petah Tikva, Israel",
            "HaRakevet Street 20, Petah Tikva, Israel",
            "Shenkar Street 9, Kiryat Ono, Israel"
        };

        double[] latitudes = new[]
       {
            31.7761, 31.7780, 31.7815, 31.7840, 31.7872, 31.7885, 31.7890, 31.7901, 31.7915, 31.7930,
            31.7945, 31.7960, 31.7975, 31.7980, 31.7995, 31.8000, 31.8010, 31.8025, 31.8030, 31.8040,
            31.8990, 31.9005, 31.9020, 31.9035, 31.9050, 31.9065, 31.9080, 31.9095, 31.9110, 31.9125,
            31.9140, 31.9155, 31.9170, 31.9185, 31.9200, 31.9215, 31.9230, 31.9245, 31.9260, 31.9275,
            32.0800, 32.0815, 32.0830, 32.0845, 32.0860, 32.0875, 32.0890, 32.0905, 32.0920, 32.0935,
            32.0950, 32.0965, 32.0980, 32.0995, 32.1010, 32.1025, 32.1040, 32.1055, 32.1070, 32.1085
        };

        double[] longitudes = new[]
        {
            35.2110, 35.2120, 35.2135, 35.2140, 35.2155, 35.2160, 35.2175, 35.2180, 35.2195, 35.2200,
            35.2215, 35.2220, 35.2235, 35.2240, 35.2255, 35.2260, 35.2275, 35.2280, 35.2295, 35.2300,
            35.0110, 35.0125, 35.0140, 35.0155, 34.9950, 34.9965, 34.9980, 34.9995, 35.0010, 35.0025,
            35.0050, 35.0065, 35.0080, 35.0095, 35.0110, 35.0125, 35.0140, 35.0155, 34.9970, 34.9985,
            34.8000, 34.8015, 34.8030, 34.8045, 34.8060, 34.8075, 34.8090, 34.8105, 34.8120, 34.8135,
            34.8150, 34.8165, 34.8180, 34.8195, 34.8210, 34.8225, 34.8240, 34.8255, 34.8270, 34.8285
        };

        // Generate a fixed amount of orders with randomized fields.
        // OrderTime is randomized around the current DAL clock to create diverse scheduling states.
        DateTime now = s_dal!.Config.Clock;
        DateTime windowStart = now.AddDays(-10);
        DateTime windowEnd = now.AddDays(2);

        for (int i = 0; i < OrdersToGenerate; i++)
        {
            int dIdx = s_rand.Next(descriptions.Length);
            int pIdx = s_rand.Next(phoneNumbers.Length);
            int nIdx = s_rand.Next(fullNames.Length);
            int aIdx = s_rand.Next(addresses.Length);

            // Calculate derived order fields from our description encoding
            double weight = CalculateWeight(descriptions[dIdx]);
            bool isBreakable = IsFragile(descriptions[dIdx]);
            OrderType orderType = GetOrderType(descriptions[dIdx]);

            // Randomize order time within a window near "now"
            DateTime orderTime = RandomDateTime(windowStart, windowEnd);

            var order = new Order(
                Id: id,
                OrderTime: orderTime,
                Latitude: latitudes[aIdx % latitudes.Length],
                Longitude: longitudes[aIdx % longitudes.Length],
                Address: addresses[aIdx],
                Description: descriptions[dIdx],
                OrderType: orderType,
                CustomerPhone: phoneNumbers[pIdx],
                CustomerName: fullNames[nIdx],
                IsBreakable: isBreakable,
                Weight: weight,
                WalkDistanceKm: null,
                DriveDistanceKm: null
            );

            s_dal!.Order.Create(order);
        }
    }

    private static void createCouriers()
    {
        string[] fullNames = new[]
        {
            "David Cohen","Sarah Levi","Michael Mizrahi","Rachel Biton","Daniel Peretz",
            "Yael Azulay","Jonathan Benami","Noa Shimon","Eitan Regev","Lior Katz",
            "Shira Mor","Ariel Harel","Omer Sela","Yaakov Rahamim","Eden Avraham",
            "Amir Elkayam","Tali Rosen","Yonatan Alon","Liat Shalev","Rami Baruch"
        };

        string[] emails = new[]
        {
            "david.cohen@gmail.com",
            "sarah.levi@outlook.com",
            "michael.mizrahi@yahoo.com",
            "rachel.biton@gmail.com",
            "daniel.peretz@walla.co.il",
            "yael.azulay@gmail.com",
            "jonathan.benami@outlook.com",
            "noa.shimon@gmail.com",
            "eitan.regev@yahoo.com",
            "lior.katz@gmail.com",
            "shira.mor@walla.co.il",
            "ariel.harel@gmail.com",
            "omer.sela@outlook.com",
            "yaakov.rahamim@gmail.com",
            "eden.avraham@yahoo.com",
            "amir.elkayam@gmail.com",
            "tali.rosen@outlook.com",
            "yonatan.alon@gmail.com",
            "liat.shalev@walla.co.il",
            "rami.baruch@gmail.com"

        };

        string[] phoneNumbers = new[]
        {
            "050-1234567",
            "052-2345678",
            "053-3456789",
            "054-4567890",
            "055-5678901",
            "056-6789012",
            "057-7890123",
            "058-8901234",
            "059-9012345",
            "050-1122334",
            "052-2233445",
            "053-3344556",
            "054-4455667",
            "055-5566778",
            "056-6677889",
            "057-7788990",
            "058-8899001",
            "059-9900112",
            "050-1010101",
            "052-2020202"
        };

        string[] passwords = new[]
        {
            "V7r!p9Kz2LmQ",
            "mT4#xP8qR1sZ",
            "G9w@b2Nf6YuH",
            "kL3$zV7pQ5tA",
            "R2p%h8Jm4XsC",
            "yB6^nW1gT9qF",
            "Z5u&v3Kc8LpM",
            "qH1*eR7tY4wS",
            "N8j(Hf)3Dk2V",
            "C4s!m6Bz9QpL",
            "uP7@k2Hn5VxR",
            "tM3#yG8qJ1sZ",
            "F9w%b4Nf6YuH",
            "aL3$zV7pQ5tB",
            "X2p^h8Jm4KsC",
            "bB6&nW1gT9qD",
            "Y5u*v3Kc8LpN",
            "rH1!eR7tY4wG",
            "M8j@c3Dk2VpS",
            "D4s#m6Bz9QrT"
        };

        // Create a small fixed set of couriers (IDs are randomized but unique)
        for (int i = 0; i < fullNames.Length; i++)
        {
            int id;
            do
                id = s_rand.Next(MIN_ID, MAX_ID);
            while (s_dal!.Courier!.Read(id) != null);

            bool isActive = s_rand.NextDouble() < 0.75; // mostly active

            VehicleType vehicleType = (VehicleType)s_rand.Next(0, 4);
            double? maxDistance = vehicleType switch
            {
                VehicleType.Bike => 10.0,
                VehicleType.Motorcycle => 40.0,
                VehicleType.Car => 70.0,
                VehicleType.Truck => 70.0,
                _ => 40.0
            };

            DateTime startWork = RandomDateTime(s_dal!.Config.Clock.AddYears(-5), s_dal.Config.Clock.AddDays(-3));

            var courier = new Courier(
                id,
                passwords[i % passwords.Length],
                fullNames[i],
                phoneNumbers[i % phoneNumbers.Length],
                emails[i % emails.Length],
                vehicleType,
                startWork,
                maxDistance,
                isActive);

            s_dal!.Courier.Create(courier);
        }
    }

    private static void createDeliveries()
    {
        var allOrders = s_dal!.Order.ReadAll().ToList();
        var allCouriers = s_dal!.Courier.ReadAll().ToList();

        DateTime now = s_dal!.Config.Clock;

        foreach (var order in allOrders)
        {
            // pick a courier that can reach (fallback to any)
            double distanceToShopKm = HaversineDistance(ShopLatitude, ShopLongitude, order.Latitude, order.Longitude) / 1000.0;
            var possible = allCouriers.Where(c => c.IsActive && (c.MaxDistance ?? 0) >= distanceToShopKm).ToList();
            var assigned = possible.Count > 0 ? possible[s_rand.Next(possible.Count)] : allCouriers[s_rand.Next(allCouriers.Count)];

            // Delivery starts at some point after order time, but within a reasonable range.
            DateTime startDeliveryTime = RandomDateTime(order.OrderTime, Max(order.OrderTime, now));

            // Randomize end status with sensible distribution.
            var status = RandomDeliveryStatus();

            DateTime? endDeliveryTime = status switch
            {
                OrderStatus.Delivered => startDeliveryTime.AddMinutes(s_rand.Next(10, 240)),
                OrderStatus.Cancelled => startDeliveryTime, // immediate cancel
                OrderStatus.CustomerUnfound => startDeliveryTime.AddMinutes(s_rand.Next(10, 120)),
                OrderStatus.RefusedByCustomer => startDeliveryTime.AddMinutes(s_rand.Next(10, 120)),
                OrderStatus.DeliveryFailed => startDeliveryTime.AddMinutes(s_rand.Next(10, 120)),
                _ => startDeliveryTime.AddMinutes(30)
            };

            // Sometimes keep delivery open (EndDeliveryTime = null) so BL can compute InProgress.
            bool keepOpen = s_rand.NextDouble() < 0.20;
            if (keepOpen)
                endDeliveryTime = null;

            // Approx distance stored on delivery
            double? actualDistance = distanceToShopKm;

            var delivery = new Delivery(
                Id: 0,
                OrderId: order.Id,
                CourierId: assigned.Id,
                shippingType: assigned.CourierType,
                StartDeliveryTime: startDeliveryTime,
                EndDeliveryTime: endDeliveryTime,
                DelvieryDistance: actualDistance,
                Status: keepOpen ? null : status);

            s_dal!.Delivery!.Create(delivery);

            // If order was completed/cancelled successfully, optionally remove from open orders list
            // (keeps variability; do NOT delete orders always)
            if (!keepOpen && (status == OrderStatus.Delivered || status == OrderStatus.Cancelled || status == OrderStatus.RefusedByCustomer))
            {
                if (s_rand.NextDouble() < 0.30)
                {
                    try { s_dal!.Order.Delete(order.Id); }
                    catch { /* ignore */ }
                }
            }
        }
    }

    private static OrderStatus RandomDeliveryStatus()
    {
        int v = s_rand.Next(0, 100);
        if (v < 55) return OrderStatus.Delivered;
        if (v < 70) return OrderStatus.Cancelled;
        if (v < 85) return OrderStatus.CustomerUnfound;
        if (v < 95) return OrderStatus.RefusedByCustomer;
        return OrderStatus.DeliveryFailed;
    }

    private static DateTime RandomDateTime(DateTime min, DateTime max)
    {
        if (max <= min) return min;
        var range = max - min;
        var ticks = (long)(s_rand.NextDouble() * range.Ticks);
        return min.AddTicks(ticks);
    }

    private static DateTime Max(DateTime a, DateTime b) => a >= b ? a : b;

    // Function that calculates the total weight of a single-item order
    static double CalculateWeight(string order)
    {
        Dictionary<string, double> productWeights = new()
        {
            { "Pots", 2.0 },
            { "Pans", 1.5 },
            { "Cutlery", 0.1 },
            { "Glassware", 1.0 },
            { "Textiles", 0.5 },
            { "Electronics", 3.0 }
        };

        string[] parts = order.Split(':');
        if (parts.Length != 2)
            throw new DalInvalidDataOperationException("Invalid order format");

        string product = parts[0].Trim();
        if (!int.TryParse(parts[1].Trim(), out int quantity))
            throw new DalInvalidDataOperationException("Invalid quantity");

        if (!productWeights.ContainsKey(product))
            throw new DalInvalidDataOperationException("Unknown product");

        return productWeights[product] * quantity;
    }

    static bool IsFragile(string order)
    {
        string product = order.Split(':')[0].Trim();
        return product == "Glassware" || product == "Electronics";
    }

    static OrderType GetOrderType(string order)
    {
        string product = order.Split(':')[0].Trim();
        if (Enum.TryParse<OrderType>(product, out var type))
            return type;
        throw new DalInvalidDataOperationException($"Unknown product: {product}");
    }

    public static double HaversineDistance(double lat1, double lon1, double lat2, double lon2)
    {
        double R = 6371e3;
        double phi1 = lat1 * Math.PI / 180;
        double phi2 = lat2 * Math.PI / 180;
        double deltaPhi = (lat2 - lat1) * Math.PI / 180;
        double deltaLambda = (lon2 - lon1) * Math.PI / 180;

        double a = Math.Sin(deltaPhi / 2) * Math.Sin(deltaPhi / 2) +
                   Math.Cos(phi1) * Math.Cos(phi2) *
                   Math.Sin(deltaLambda / 2) * Math.Sin(deltaLambda / 2);
        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return R * c;
    }
}

