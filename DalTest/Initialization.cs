namespace DalTest;
using DalApi;
using DO;
using System.Runtime.InteropServices;
using System.Xml.Linq;
using Dal;

/// <summary>
/// Static class responsible for initializing test data in the DAL layer.
/// Provides functionality to create sample data for couriers, orders, deliveries, and system configuration.
/// </summary>

/// === Regarding the distances between the places, it was not so clear what to do, so I did as I understood ===
/// === I used chat-GPT in this cs file to help me with some calc fanctions (written down), 
/// and to create the big arrays of data. ===

public static class Initialization
{
    //private static IConfig? s_dalConfig;//stage1
    //private static ICourier? s_dalCourier;//stage1
    //private static IOrder? s_dalOrder;//stage1
    //private static IDelivery? s_dalDelivery;//stage1
    private static IDal? s_dal;//stage2

    private static readonly Random s_rand = new();

    // === Constants for random IDs & phones (tweak if needed) ===
    private const int MIN_ID = 200_000_000; // example range for personal-like IDs
    private const int MAX_ID = 400_000_000;

    // ===== Latitude and Longitude of Jaffa Street 100, Jerusalem, Israel - approximate shop location =====
    private static double ShopLatitude = 31.7761;   // Approximate latitude
    private static double ShopLongitude = 35.2110;  // Approximate longitude

    //public static void Do(IDal dal) //stage2
    public static void Do() //stage4
    {
        //s_dalCourier = dalCourier ?? throw new NullReferenceException("DAL can not be null!");//stage1
        //s_dalOrder = dalOrder ?? throw new NullReferenceException("DAL can not be null!");//stage1
        //s_dalDelivery = dalDelivery ?? throw new NullReferenceException("DAL can not be null!");//stage1
        //s_dalConfig = dalConfig ?? throw new NullReferenceException("DAL can not be null!");//stage1
        //s_dal = dal ?? throw new DalInvalidDataOperationException("DAL object can not be null!"); // stage 2
        
        s_dal = DalApi.Factory.Get; //stage 4
        Console.WriteLine("Reset Configuration values and List values...");
        
        //s_dalCourier.DeleteAll();//stage1
        //s_dalOrder.DeleteAll();//stage1
        //s_dalDelivery.DeleteAll();//stage1
        //s_dalConfig.Reset();//stage1
        s_dal.ResetDB();//stage 2


        Console.WriteLine("Initializing Couriers list ...");
        createCouriers();
        Console.WriteLine("Initializing Orders list ...");
        createOrders();
        Console.WriteLine("Initializing Config values ...");
        createDeliveries();
    }

    private static void createOrders()
    {
        int Id = 0;

        string[] Description = new[]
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

        string[] FullNames = new[]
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

        string[] PhoneNumbers = new[]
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

        double[] Latitudes = new[]
       {
            31.7761, 31.7780, 31.7815, 31.7840, 31.7872, 31.7885, 31.7890, 31.7901, 31.7915, 31.7930,
            31.7945, 31.7960, 31.7975, 31.7980, 31.7995, 31.8000, 31.8010, 31.8025, 31.8030, 31.8040,
            31.8990, 31.9005, 31.9020, 31.9035, 31.9050, 31.9065, 31.9080, 31.9095, 31.9110, 31.9125,
            31.9140, 31.9155, 31.9170, 31.9185, 31.9200, 31.9215, 31.9230, 31.9245, 31.9260, 31.9275,
            32.0800, 32.0815, 32.0830, 32.0845, 32.0860, 32.0875, 32.0890, 32.0905, 32.0920, 32.0935,
            32.0950, 32.0965, 32.0980, 32.0995, 32.1010, 32.1025, 32.1040, 32.1055, 32.1070, 32.1085
        };

        double[] Longitudes = new[]
        {
            35.2110, 35.2120, 35.2135, 35.2140, 35.2155, 35.2160, 35.2175, 35.2180, 35.2195, 35.2200,
            35.2215, 35.2220, 35.2235, 35.2240, 35.2255, 35.2260, 35.2275, 35.2280, 35.2295, 35.2300,
            35.0110, 35.0125, 35.0140, 35.0155, 34.9950, 34.9965, 34.9980, 34.9995, 35.0010, 35.0025,
            35.0050, 35.0065, 35.0080, 35.0095, 35.0110, 35.0125, 35.0140, 35.0155, 34.9970, 34.9985,
            34.8000, 34.8015, 34.8030, 34.8045, 34.8060, 34.8075, 34.8090, 34.8105, 34.8120, 34.8135,
            34.8150, 34.8165, 34.8180, 34.8195, 34.8210, 34.8225, 34.8240, 34.8255, 34.8270, 34.8285
        };

        //create orders by those data arrays
        foreach (var name in FullNames)
        {
            int index = 0;

            //calc weight and isBreakable and check orderType from methods below, using the data arrrays
            double weight = CalculateWeight(Description[index]);
            bool isBreakable = IsFragile(Description[index]);
            OrderType orderType = GetOrderType(Description[index]);

            DateTime Start = new DateTime(1995, 1, 1);
            DateTime Bdt = Start.AddDays(s_rand.Next((s_dal!.Config.Clock - Start).Days));

            string CustomerName = name;
            string CustomerPhone = PhoneNumbers[index];

            string Address = addresses[index];
            double Latitude = Latitudes[index];
            double Longitude = Longitudes[index++];

            var order = new Order(
                Id: Id,
                OrderTime: Bdt,
                Latitude: Latitude,
                Longitude: Longitude,
                Address: Address,
                Description: Description[index],
                OrderType: orderType,
                CustomerPhone: CustomerPhone,
                CustomerName: CustomerName,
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
        string[] FullNames = new[]
        {
            "David Cohen","Sarah Levi","Michael Mizrahi","Rachel Biton","Daniel Peretz",
            "Yael Azulay","Jonathan Benami","Noa Shimon","Eitan Regev","Lior Katz",
            "Shira Mor","Ariel Harel","Omer Sela","Yaakov Rahamim","Eden Avraham",
            "Amir Elkayam","Tali Rosen","Yonatan Alon","Liat Shalev","Rami Baruch"
        };

        string[] Emails = new[]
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

        string[] PhoneNumbers = new[]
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

        string[] passwords = new[] //Encrypted passwords by Google standard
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

        //create couriers by those data arrays
        foreach (var courierName in FullNames)
        {
            int Index = 0;
            int Id;
            do
                Id = s_rand.Next(MIN_ID, MAX_ID);
            while (s_dal!.Courier!.Read(Id) != null);

            //most of the couriers are active, few are not
            bool IsActive = (Index < 14) ? true : false;

            string Email = Emails[Index];
            string Password = passwords[Index];
            string PhoneNumber = PhoneNumbers[Index++];

            VehicleType VehicleType = (VehicleType)s_rand.Next(0, 4); // Assuming 4 vehicle types
            double? MaxDistance = null;

            //determine max distance by vehicle type
            switch (VehicleType)
            {
                case VehicleType.Bike:
                    MaxDistance = 10.0;
                    break;

                case VehicleType.Motorcycle:
                    MaxDistance = 40.0;
                    break;

                case VehicleType.Car:
                case VehicleType.Truck:
                    MaxDistance = 70.0;
                    break;
            }

            DateTime Start = new DateTime(1995, 1, 1);
            DateTime Bdt = Start.AddDays(s_rand.Next((s_dal!.Config.Clock - Start).Days));

            var courier = new Courier
                (
                  Id, 
                  Password, 
                  courierName, 
                  PhoneNumber, 
                  Email, 
                  VehicleType, 
                  Bdt, 
                  MaxDistance, 
                  IsActive
                );
            s_dal!.Courier.Create(courier);
        }
    }

    private static void createDeliveries()
    {
        //create deliveries for all orders in the system and use all couriers in the system
        var allOrders = s_dal!.Order.ReadAll();
        var allCouriers = s_dal!.Courier.ReadAll();

        //create deliveries by this data
        foreach (var order in allOrders)
        {
            int OrderId = order.Id;

            //use bleow method to calculate distance between shop and order destination
            double distanceToShop = HaversineDistance(ShopLatitude, ShopLongitude, order.Latitude, order.Longitude)
                                    / 1000.0; // in km
            var RandCurrier = allCouriers.Where(c => c.IsActive && c.MaxDistance >= distanceToShop)
                .OrderBy(c => s_rand.Next()).FirstOrDefault()!;

            VehicleType vehicleType;

            //determine vehicle type by order weight
            if (order.Weight > 8.0)
            {
                vehicleType = VehicleType.Truck;
            }
            else if (order.Weight > 6.0)
            {
                vehicleType = VehicleType.Car;
            }
            else if (order.Weight > 3.0)
            {
                vehicleType = VehicleType.Motorcycle;
            }
            else
            {
                vehicleType = VehicleType.Bike;
            }

            DateTime start = order.OrderTime;
            DateTime StartDeliveryTime = start.AddMinutes(s_rand.Next((s_dal!.Config.Clock - start).Minutes));
            DateTime EndDeliveryTime = StartDeliveryTime;

            //calc normal precentages for each status 
            int statusValue = s_rand.Next(0, 100);
            OrderStatus orderStatus;
            if (statusValue < 50)
            {
                orderStatus = OrderStatus.Delivered;
            }
            else if (statusValue < 70)
            {
                orderStatus = OrderStatus.Cancelled;
            }
            else if (statusValue < 90)
            {
                orderStatus = OrderStatus.CustomerUnfound;
            }
            else
            {
                orderStatus = OrderStatus.RefusedByCustomer;
            }

            //determine end delivery time and delete order from system if needed
            switch (orderStatus)
            {
                case OrderStatus.Delivered:
                case OrderStatus.RefusedByCustomer:
                    {
                        EndDeliveryTime = StartDeliveryTime.AddMinutes(s_rand.Next((s_dal!.Config.Clock - StartDeliveryTime)
                            .Minutes));
                        s_dal!.Order.Delete(OrderId);
                        break;
                    }
                case OrderStatus.Cancelled:
                    {
                        // Assuming cancellation happens before delivery starts
                        EndDeliveryTime = StartDeliveryTime;
                        s_dal!.Order.Delete(OrderId);
                        break;
                    }
                case OrderStatus.CustomerUnfound:
                case OrderStatus.DeliveryFailed:
                    {
                        EndDeliveryTime = StartDeliveryTime.AddMinutes(s_rand.Next((s_dal!.Config.Clock - StartDeliveryTime)
                            .Minutes));
                        break;
                    }
            }


            var delivery = new Delivery(0, OrderId, RandCurrier.Id, vehicleType,
                                        StartDeliveryTime, EndDeliveryTime,
                                        distanceToShop, orderStatus);
            s_dal!.Delivery!.Create(delivery);
        }
    }

    // Function that calculates the total weight of a single-item order
    static double CalculateWeight(string order)
    {
        // Define weight per product (in kilograms)
        Dictionary<string, double> productWeights = new Dictionary<string, double>
        {
            { "Pots", 2.0 },
            { "Pans", 1.5 },
            { "Cutlery", 0.1 },
            { "Glassware", 1.0 },
            { "Textiles", 0.5 },
            { "Electronics", 3.0 }
        };

        // Split the order into product and quantity
        string[] parts = order.Split(':');
        if (parts.Length != 2)
        {
            throw new DalInvalidDataOperationException("Invalid order format");
        }

        string product = parts[0].Trim();
        if (!int.TryParse(parts[1].Trim(), out int quantity))
        {
            throw new DalInvalidDataOperationException("Invalid quantity");
        }

        if (!productWeights.ContainsKey(product))
        {
            throw new DalInvalidDataOperationException("Unknown product");
        }

        // Calculate total weight
        return productWeights[product] * quantity;
    }

    // Function that checks if the order is fragile
    static bool IsFragile(string order)
    {
        // Get the product name
        string product = order.Split(':')[0].Trim();

        // Return true if the product is Glassware or Electronics
        return product == "Glassware" || product == "Electronics";
    }

    // Function that returns the OrderType enum based on a single-item order string
    static OrderType GetOrderType(string order)
    {
        // Split the order string by ':' to get the product name
        string product = order.Split(':')[0].Trim();

        // Try to parse the product name to the OrderType enum
        if (Enum.TryParse<OrderType>(product, out OrderType type))
        {
            return type;
        }
        else
        {
            throw new DalInvalidDataOperationException($"Unknown product: {product}");
        }
    }

    // Function that calculates the Haversine distance between two geographical points by formula
    public static double HaversineDistance(double lat1, double lon1, double lat2, double lon2)
    {
        double R = 6371e3; // Radius of Earth in meters
        double phi1 = lat1 * Math.PI / 180;
        double phi2 = lat2 * Math.PI / 180;
        double deltaPhi = (lat2 - lat1) * Math.PI / 180;
        double deltaLambda = (lon2 - lon1) * Math.PI / 180;

        double a = Math.Sin(deltaPhi / 2) * Math.Sin(deltaPhi / 2) +
                   Math.Cos(phi1) * Math.Cos(phi2) *
                   Math.Sin(deltaLambda / 2) * Math.Sin(deltaLambda / 2);
        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        double distance = R * c; // in meters
        return distance;
    }
}

