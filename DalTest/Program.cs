namespace DalTest;
using System.Globalization;
using DalApi;
using Dal;
using DO;
/// <summary>
/// Console application for testing the Data Access Layer (DAL) implementation.
/// Provides a command-line interface for CRUD operations on Couriers, Orders, and Deliveries.
/// </summary>
/// === we use chat GPT to generate this file by the rules ===
internal class Program
{
    /// <summary>
    /// DAL interface implementations for accessing data entities
    /// </summary>
    //private static IStudent? s_dalStudent = new StudentImplementation(); //stage 1
    //private static ICourse? s_dalCourse = new CourseImlementation(); //stage 1
    //private static ILink? s_dalLink = new LinkImplementation(); //stage 1
    //private static IConfig? s_dalConfig = new ConfigImplementation(); //stage 1
    static readonly IDal s_dal = new DalList(); //stage 2

    /// <summary>
    /// Enums for menu navigation
    /// </summary>
    private enum MainMenu { Couriers = 1, Orders, Deliveries, Config, Init, PrintAll, Reset, Exit = 0 }
    private enum CrudMenu { Create = 1, Read, ReadAll, Update, Delete, DeleteAll, Back = 0 }
    private enum ConfigMenu
    {
        ShowClock = 1, SetClockExact, AdvanceMinute, AdvanceHour,
        AdvanceDay, ShowValue, SetManagerId, SetManagerPassword, SetCompanyAddress,
        SetLatitude, SetLongitude, SetMaxAirDistanceKm, SetCarSpeed, SetMotorcycleSpeed,
        SetBicycleSpeed, SetTruckSpeed, SetMaxSupplyRangeHours, SetRiskRangeHours,
        SetInactivityRangeDays, ResetAll, Back = 0
    }

    /// <summary>
    /// Main entry point of the application. Handles the main menu loop and global exception handling.
    /// </summary>
    static void Main(string[] args)
    {
        try
        {
            while (true)
            {
                switch (ShowMainMenu())
                {


                    case MainMenu.Couriers:
                        RunCrudLoopForCouriers();
                        break;

                    case MainMenu.Orders:
                        RunCrudLoopForOrders();
                        break;

                    case MainMenu.Deliveries:
                        RunCrudLoopForDeliveries();
                        break;

                    case MainMenu.Config:
                        RunConfigLoop();
                        break;
                    case MainMenu.Init:
                        DoInitialization();
                        Pause();
                        break;
                    case MainMenu.PrintAll:
                        Console.WriteLine("\n-- Couriers --");
                        foreach (var co in s_dal!.Courier.ReadAll())
                            Console.WriteLine(co);
                        Console.WriteLine("\n-- Orders --");
                        foreach (var or in s_dal!.Order.ReadAll())
                            Console.WriteLine(or);
                        Console.WriteLine("\n-- Deliveries --");
                        foreach (var de in s_dal!.Delivery.ReadAll())
                            Console.WriteLine(de);
                        Pause();
                        break;
                    case MainMenu.Reset:
                        s_dal!.Courier.DeleteAll();
                        s_dal!.Order.DeleteAll();
                        s_dal!.Delivery.DeleteAll();
                        s_dal!.Config.Reset();
                        Console.WriteLine("All data reset.");
                        Pause();
                        break;
                    case MainMenu.Exit:
                        return;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n[ERROR] {ex.Message}\n");
        }
    }

    /// <summary>
    /// Initializes the system with test data and displays entity counts
    /// </summary>
    private static void DoInitialization()
    {
        Console.WriteLine("\n-- Initialization --");
        //Initialization.Do(s_dalStudent, s_dalCourse, s_dalLink, s_dalConfig); //stage 1
        Initialization.Do(s_dal); //stage 2

    }

    /// <summary>
    /// Displays the main menu and returns the user's selection
    /// </summary>
    /// <returns>Selected menu option as MainMenu enum</returns>
    private static MainMenu ShowMainMenu()
    {
        Console.WriteLine(@"
        ================= MAIN MENU =================
        1) Couriers
        2) Orders
        3) Deliveries   
        4) Config 
        5) initialization
        6) Print All
        7) Reset All
        0) Exit
        ---------------------------------------------");
        return (MainMenu)ReadInt("Choose: ", 0, 7);
    }

    /// <summary>
    /// Displays a CRUD menu for a specific entity type
    /// </summary>
    /// <param name="title">Title of the menu to display</param>
    /// <returns>Selected CRUD operation as CrudMenu enum</returns>
    private static CrudMenu ShowCrudMenu(string title)
    {
        Console.WriteLine($@"
        ------ {title} ------
        1) Create
        2) Read by Id
        3) Read All
        4) Update (by Id)
        5) Delete (by Id)
        6) Delete All
        0) Back
        ---------------------");
        return (CrudMenu)ReadInt("Choose: ", 0, 6);
    }

    /// <summary>
    /// Handles the configuration menu loop for system settings
    /// </summary>
    private static void RunConfigLoop()
    {
        while (true)
        {
            Console.WriteLine(@"
        ------ Config ------
        1)  Show Clock
        2)  Set Clock (exact: yyyy-MM-dd HH:mm)
        3)  Advance minute
        4)  Advance hour
        5)  Advance day
        6)  Show value (choose field)
        7)  Set ManagerId
        8)  Set ManagerPassword
        9)  Set CompanyAddress
        10) Set Latitude (nullable)
        11) Set Longitude (nullable)
        12) Set MaxAirDistanceKm (nullable)
        13) Set Car speed (km/h)
        14) Set Motorcycle speed (km/h)
        15) Set Bicycle speed (km/h)
        16) Set Truck speed (km/h)
        17) Set MaxSupplyRange (hours)
        18) Set RiskRange (hours)
        19) Set InactivityRange (days)
        20) Reset configuration
        0)  Back
        --------------------");
        var choice = (ConfigMenu)ReadInt("Choose: ", 0, 20);
        if (choice == ConfigMenu.Back) return;

            try
            {
                switch (choice)
                {
                    case ConfigMenu.ShowClock:
                        Console.WriteLine(s_dal!.Config.Clock); 
                        break;

                    case ConfigMenu.SetClockExact:
                        {
                            var s = ReadString("Enter new clock (yyyy-MM-dd HH:mm): ");
                            if (DateTime.TryParseExact(s, "yyyy-MM-dd HH:mm",
                                CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                            {
                                s_dal!.Config.Clock = dt;
                                Console.WriteLine("Clock updated.");
                            }
                            else Console.WriteLine("Invalid format.");
                            break;
                        }

                    case ConfigMenu.AdvanceMinute:
                        s_dal!.Config.Clock = s_dal!.Config.Clock.AddMinutes(1);
                        Console.WriteLine("Clock +1 minute.");
                        break;

                    case ConfigMenu.AdvanceHour:
                        s_dal!.Config.Clock = s_dal!.Config.Clock.AddHours(1);
                        Console.WriteLine("Clock +1 hour.");
                        break;

                    case ConfigMenu.AdvanceDay:
                        s_dal!.Config.Clock = s_dal!.Config.Clock.AddDays(1);
                        Console.WriteLine("Clock +1 day.");
                        break;

                    case ConfigMenu.ShowValue:
                        {
                            Console.WriteLine(@"
                            Which value?
                            1) ManagerId
                            2) ManagerPassword
                            3) CompanyAddress
                            4) Latitude
                            5) Longitude
                            6) MaxAirDistanceKm
                            7) CarAverageSpeedKmh
                            8) MotorcycleAverageSpeedKmh
                            9) BicycleAverageSpeedKmh
                            10) TruckAverageSpeedKmh
                            11) MaxSupplyRange
                            12) RiskRange
                            13) InactivityRange
                            0) Back");
                            int sub = ReadInt("Choose: ", 0, 13);
                            if (sub == 0) break;

                            switch (sub)
                            {
                                case 1: Console.WriteLine(s_dal!.Config.ManagerId); break;
                                case 2: Console.WriteLine(s_dal!.Config.ManagerPassword); break;
                                case 3: Console.WriteLine(s_dal!.Config.CompanyAddress); break;
                                case 4: Console.WriteLine(s_dal!.Config.Latitude); break;
                                case 5: Console.WriteLine(s_dal!.Config.Longitude); break;
                                case 6: Console.WriteLine(s_dal!.Config.MaxAirDistanceKm); break;
                                case 7: Console.WriteLine(s_dal!.Config.CarAverageSpeedKmh); break;
                                case 8: Console.WriteLine(s_dal!.Config.MotorcycleAverageSpeedKmh); break;
                                case 9: Console.WriteLine(s_dal!.Config.BicycleAverageSpeedKmh); break;
                                case 10: Console.WriteLine(s_dal!.Config.TruckAverageSpeedKmh); break;
                                case 11: Console.WriteLine(s_dal!.Config.MaxSupplyRange); break;
                                case 12: Console.WriteLine(s_dal!.Config.RiskRange); break;
                                case 13: Console.WriteLine(s_dal!.Config.InactivityRange); break;
                            }
                            break;
                        }

                    case ConfigMenu.SetManagerId:
                        s_dal!.Config.ManagerId = ReadInt("ManagerId: ");
                        Console.WriteLine("OK.");
                        break;

                    case ConfigMenu.SetManagerPassword:
                        s_dal!.Config.ManagerPassword = ReadString("ManagerPassword (allow empty): ", allowEmpty: true);
                        Console.WriteLine("OK.");
                        break;

                    case ConfigMenu.SetCompanyAddress:
                        {
                            var addr = ReadString("CompanyAddress (allow empty => null): ", allowEmpty: true);
                            s_dal!.Config.CompanyAddress = string.IsNullOrWhiteSpace(addr) ? null : addr;
                            Console.WriteLine("OK.");
                            break;
                        }

                    case ConfigMenu.SetLatitude:
                        s_dal!.Config.Latitude = ReadNullableDouble("Latitude (empty => null): ");
                        Console.WriteLine("OK.");
                        break;

                    case ConfigMenu.SetLongitude:
                        s_dal!.Config.Longitude = ReadNullableDouble("Longitude (empty => null): ");
                        Console.WriteLine("OK.");
                        break;

                    case ConfigMenu.SetMaxAirDistanceKm:
                        s_dal!.Config.MaxAirDistanceKm = ReadNullableDouble("MaxAirDistanceKm (km; empty => null): ");
                        Console.WriteLine("OK.");
                        break;

                    case ConfigMenu.SetCarSpeed:
                        s_dal!.Config.CarAverageSpeedKmh = ReadDouble("Car speed (km/h): ");
                        Console.WriteLine("OK.");
                        break;

                    case ConfigMenu.SetMotorcycleSpeed:
                        s_dal!.Config.MotorcycleAverageSpeedKmh = ReadDouble("Motorcycle speed (km/h): ");
                        Console.WriteLine("OK.");
                        break;

                    case ConfigMenu.SetBicycleSpeed:
                        s_dal!.Config.BicycleAverageSpeedKmh = ReadDouble("Bicycle speed (km/h): ");
                        Console.WriteLine("OK.");
                        break;

                    case ConfigMenu.SetTruckSpeed:
                        s_dal!.Config.TruckAverageSpeedKmh = ReadDouble("Truck speed (km/h): ");
                        Console.WriteLine("OK.");
                        break;

                    case ConfigMenu.SetMaxSupplyRangeHours:
                        s_dal!.Config.MaxSupplyRange = TimeSpan.FromHours(ReadDouble("MaxSupplyRange (hours): "));
                        Console.WriteLine("OK.");
                        break;

                    case ConfigMenu.SetRiskRangeHours:
                        s_dal!.Config.RiskRange = TimeSpan.FromHours(ReadDouble("RiskRange (hours): "));
                        Console.WriteLine("OK.");
                        break;

                    case ConfigMenu.SetInactivityRangeDays:
                        s_dal!.Config.InactivityRange = TimeSpan.FromDays(ReadDouble("InactivityRange (days): "));
                        Console.WriteLine("OK.");
                        break;

                    case ConfigMenu.ResetAll:
                        Console.WriteLine("Resetting configuration");
                        s_dal!.Config.Reset();     
                        Console.WriteLine("Done.");
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] {ex.Message}");
            }

            Pause();
        }
    }

    /// <summary>
    /// Handles the CRUD operations loop for Courier entities
    /// </summary>
    private static void RunCrudLoopForCouriers()
    {
        while (true)
        {
            var ch = ShowCrudMenu("Couriers");
            if (ch == CrudMenu.Back) return;

            try
            {
                switch (ch)
                {
                    case CrudMenu.Create:
                        var c = ReadCourierFromUser();
                        s_dal!.Courier.Create(c);
                        Console.WriteLine("Courier created.");
                        break;

                    case CrudMenu.Read:
                        {
                            int id = ReadInt("Id: ");
                            var found = s_dal!.Courier.Read(id);
                            Console.WriteLine(found is null ? "Not found." : found);
                        }
                        break;

                    case CrudMenu.ReadAll:
                        foreach (var co in s_dal!.Courier.ReadAll())
                            Console.WriteLine(co);
                        break;

                    case CrudMenu.Update:
                        {
                            int id = ReadInt("Id to update: ");
                            var old = s_dal!.Courier.Read(id) ?? throw new Exception("Courier not found");
                            var updated = ReadCourierFromUser(old.Id); // שומר את ה-Id
                            s_dal!.Courier.Update(updated);
                            Console.WriteLine("Courier updated.");
                        }
                        break;

                    case CrudMenu.Delete:
                        s_dal!.Courier.Delete(ReadInt("Id to delete: "));
                        Console.WriteLine("Courier deleted.");
                        break;

                    case CrudMenu.DeleteAll:
                        s_dal!.Courier.DeleteAll();
                        Console.WriteLine("Deleted all");
                        break;
                }

            }
            catch (Exception ex) { Console.WriteLine($"[ERROR] {ex.Message}"); }

            Pause();
        }
    }

    /// <summary>
    /// Handles the CRUD operations loop for Order entities
    /// </summary>
    private static void RunCrudLoopForOrders()
    {
        while (true)
        {
            var ch = ShowCrudMenu("Orders");
            if (ch == CrudMenu.Back) return;

            try
            {
                switch (ch)
                {
                    case CrudMenu.Create:
                        var o = ReadOrderFromUser();
                        s_dal!.Order.Create(o);
                        Console.WriteLine("Order created (auto-id).");
                        break;

                    case CrudMenu.Read:
                        {
                            int id = ReadInt("Id: ");
                            var found = s_dal!.Order.Read(id);
                            Console.WriteLine(found is null ? "Not found." : found);
                        }
                        break;

                    case CrudMenu.ReadAll:
                        foreach (var or in s_dal!.Order.ReadAll())
                            Console.WriteLine(or);
                        break;

                    case CrudMenu.Update:
                        {
                            int id = ReadInt("Id to update: ");
                            var old = s_dal!.Order.Read(id) ?? throw new Exception("Order not found");
                            var updated = ReadOrderFromUser(old.Id); // נשמור Id קיים
                            s_dal!.Order.Update(updated);
                            Console.WriteLine("Order updated.");
                        }
                        break;

                    case CrudMenu.Delete:
                        s_dal!.Order.Delete(ReadInt("Id to delete: "));
                        Console.WriteLine("Order deleted.");
                        break;

                    case CrudMenu.DeleteAll:
                        s_dal!.Order.DeleteAll();
                        Console.WriteLine("Deleted all");
                        break;
                }
            }
            catch (Exception ex) { Console.WriteLine($"[ERROR] {ex.Message}"); }

            Pause();
        }
    }

    /// <summary>
    /// Handles the CRUD operations loop for Delivery entities
    /// </summary>
    private static void RunCrudLoopForDeliveries()
    {
        while (true)
        {
            var ch = ShowCrudMenu("Deliveries");
            if (ch == CrudMenu.Back) return;

            try
            {
                switch (ch)
                {
                    case CrudMenu.Create:
                        var d = ReadDeliveryFromUser(); // Id=0 → Auto-ID במימוש
                        s_dal!.Delivery.Create(d);
                        Console.WriteLine("Delivery created (auto-id).");
                        break;

                    case CrudMenu.Read:
                        {
                            int id = ReadInt("Id: ");
                            var found = s_dal!.Delivery.Read(id);
                            Console.WriteLine(found is null ? "Not found." : found);
                        }
                        break;

                    case CrudMenu.ReadAll:
                        foreach (var de in s_dal!.Delivery.ReadAll())
                            Console.WriteLine(de);
                        break;

                    case CrudMenu.Update:
                        {
                            int id = ReadInt("Id to update: ");
                            var old = s_dal!.Delivery.Read(id) ?? throw new Exception("Delivery not found");
                            var updated = ReadDeliveryFromUser(old.Id); // שומר Id
                            s_dal!.Delivery.Update(updated);
                            Console.WriteLine("Delivery updated.");
                        }
                        break;

                    case CrudMenu.Delete:
                        s_dal!.Delivery.Delete(ReadInt("Id to delete: "));
                        Console.WriteLine("Delivery deleted.");
                        break;

                    case CrudMenu.DeleteAll:
                        s_dal!.Delivery.DeleteAll();
                        Console.WriteLine("Deleted all");
                        break;
                }
            }
            catch (Exception ex) { Console.WriteLine($"[ERROR] {ex.Message}"); }

            Pause();
        }
    }

    /// <summary>
    /// Reads Courier data from user input
    /// </summary>
    /// <param name="fixedId">Optional ID to use instead of requesting from user</param>
    /// <returns>New Courier instance with user-provided data</returns>
    private static Courier ReadCourierFromUser(int? fixedId = null)
    {
        int id = fixedId ?? ReadInt("Courier Id (integer; required): ");
        string name = ReadString("Full Name: ");
        string phone = ReadString("Phone: ");
        string email = ReadString("Email: ");
        Console.WriteLine("VehicleType: 0=Bike, 1=Motorcycle, 2=Car, 3=Truck");
        var vType = (VehicleType)ReadInt("VehicleType: ", 0, 3);

        DateTime start = ReadDateTime("StartWorkTime (yyyy-MM-dd HH:mm) [empty=Clock-1y]: ", allowEmpty: true)
                         ?? s_dal!.Config.Clock.AddYears(-1);

        int maxDist = ReadInt("MaxDistance (km): ", 1, 500);
        bool active = ReadBool("IsActive (y/n): ");
        string pwd = ReadString("Password (optional; empty=auto): ", allowEmpty: true);
        if (string.IsNullOrWhiteSpace(pwd)) pwd = $"pw{id % 1000:000}";

        return new Courier(id,start) { Password = pwd, FullName = name, Email = email, PhoneNumber = phone,
                                    CourierType = vType, MaxDistance = maxDist, IsActive = active };
    }

    /// <summary>
    /// Reads Order data from user input
    /// </summary>
    /// <param name="fixedId">Optional ID to use instead of requesting from user</param>
    /// <returns>New Order instance with user-provided data</returns>
    private static Order ReadOrderFromUser(int? fixedId = null)
    {
        int id = fixedId ?? 0; // Auto-ID
        Console.WriteLine("OrderType: 0=Pots,1=Pans,2=Cutlery,3=Glassware,4=Textiles,5=Electronics");
        var type = (OrderType)ReadInt("OrderType: ", 0, 5);

        string address = ReadString("Address: ");
        double lat = ReadDouble("Latitude: ");
        double lon = ReadDouble("Longitude: ");
        string custName = ReadString("CustomerName: ");
        string custPhone = ReadString("CustomerPhone: ");
        bool isBreakable = ReadBool("IsBreakable (y/n): ");
        double weight = ReadDouble("Weight (kg): ");
        DateTime orderTime = ReadDateTime("OrderTime (yyyy-MM-dd HH:mm) [empty=Clock]: ", allowEmpty: true)
                             ?? s_dal!.Config.Clock;
        string? desc = ReadString("Description (optional): ", allowEmpty: true);

        return new Order(id, orderTime) { CustomerName = custName, CustomerPhone = custPhone, Address = address,
                                        Latitude = lat, Longitude = lon, IsBreakable = isBreakable, Weight = weight,
                                         Description = desc};
    }

    /// <summary>
    /// Reads Delivery data from user input
    /// </summary>
    /// <param name="fixedId">Optional ID to use instead of requesting from user</param>
    /// <returns>New Delivery instance with user-provided data</returns>
    private static Delivery ReadDeliveryFromUser(int? fixedId = null)
    {
        int id = fixedId ?? 0; // Auto-ID
        int orderId = ReadInt("OrderId: ");
        int courierId = ReadInt("CourierId: ");
        Console.WriteLine("ShippingType: 0=Bike,1=Motorcycle,2=Car,3=Truck");
        var ship = (VehicleType)ReadInt("ShippingType: ", 0, 3);

        DateTime start = ReadDateTime("StartDeliveryTime (yyyy-MM-dd HH:mm) [empty=Clock]: ", allowEmpty: true)
                         ?? s_dal!.Config.Clock;

        DateTime? end = ReadDateTime("EndDeliveryTime (yyyy-MM-dd HH:mm) [empty=null]: ", allowEmpty: true);
        double? dist = ReadNullableDouble("DeliveryDistance [empty=null]: ");

        Console.WriteLine("Status: 0=Delivered,1=CustomerUnfound,2=RefusedByCustomer,3=DeliveryFailed,4=Cancelled");
        var status = (OrderStatus)ReadInt("Status: ", 0, 4);

        return new Delivery(id, orderId, courierId, ship, start, end, dist, status);
    }

    /// <summary>
    /// Reads an integer value from console input with optional range validation
    /// </summary>
    /// <param name="prompt">Text to display as input prompt</param>
    /// <param name="min">Optional minimum allowed value</param>
    /// <param name="max">Optional maximum allowed value</param>
    /// <returns>Valid integer within the specified range</returns>
    private static int ReadInt(string prompt, int? min = null, int? max = null)
    {
        while (true)
        {
            Console.Write(prompt);
            var s = Console.ReadLine();
            if (int.TryParse(s, out int v))
            {
                if (min.HasValue && v < min.Value) continue;
                if (max.HasValue && v > max.Value) continue;
                return v;
            }
            Console.WriteLine("Invalid int. Try again.");
        }
    }

    /// <summary>
    /// Reads a double value from console input
    /// </summary>
    /// <param name="prompt">Text to display as input prompt</param>
    /// <returns>Valid double value</returns>
    private static double ReadDouble(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            if (double.TryParse(Console.ReadLine(), NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
                return v;
        }
    }

    /// <summary>
    /// Reads an optional double value from console input
    /// </summary>
    /// <param name="prompt">Text to display as input prompt</param>
    /// <returns>Nullable double value, null if input is empty</returns>
    private static double? ReadNullableDouble(string prompt)
    {
        Console.Write(prompt);
        var s = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(s)) return null;
        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : null;
    }

    /// <summary>
    /// Reads a DateTime value from console input
    /// </summary>
    /// <param name="prompt">Text to display as input prompt</param>
    /// <param name="allowEmpty">Whether empty input is allowed</param>
    /// <returns>DateTime value, or null if empty input is allowed and provided</returns>
    private static DateTime? ReadDateTime(string prompt, bool allowEmpty = false)
    {
        Console.Write(prompt);
        var s = Console.ReadLine();
        if (allowEmpty && string.IsNullOrWhiteSpace(s)) return null;
        if (DateTime.TryParse(s, out DateTime dt))
            return dt;
        Console.WriteLine("Invalid datetime.");
        return ReadDateTime(prompt, allowEmpty);
    }

    /// <summary>
    /// Reads a string value from console input
    /// </summary>
    /// <param name="prompt">Text to display as input prompt</param>
    /// <param name="allowEmpty">Whether empty input is allowed</param>
    /// <returns>String value, repeats prompt if empty input not allowed</returns>
    private static string ReadString(string prompt, bool allowEmpty = false)
    {
        Console.Write(prompt);
        var s = Console.ReadLine() ?? "";
        if (!allowEmpty && string.IsNullOrWhiteSpace(s))
            return ReadString(prompt, allowEmpty);
        return s;
    }

    /// <summary>
    /// Reads a boolean value from console input
    /// </summary>
    /// <param name="prompt">Text to display as input prompt</param>
    /// <returns>Boolean value based on user input (y/yes/true/1 = true)</returns>
    private static bool ReadBool(string prompt)
    {
        Console.Write(prompt);
        var s = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
        return s == "y" || s == "yes" || s == "true" || s == "1";
    }

    /// <summary>
    /// Pauses execution until user presses Enter
    /// </summary>
    private static void Pause()
    {
        Console.WriteLine("\nPress Enter to continue...");
        Console.ReadLine();
    }
}