using System.Globalization;
using DalApi;
using Dal;          // מחלקות המימוש שלנו ב-DalList
using DO;          // טיפוסי ה-DO
namespace DalTest;
/// <summary>
/// Console application for testing the Data Access Layer (DAL) implementation.
/// Provides a command-line interface for CRUD operations on Couriers, Orders, and Deliveries.
/// </summary>
internal class Program
{
    /// <summary>
    /// DAL interface implementations for accessing data entities
    /// </summary>
    private static ICourier? s_dalCourier = new CourierImplementation();
    private static IOrder? s_dalOrder = new OrderImplementation();
    private static IDelivery? s_dalDelivery = new DeliveryImplementation();
    private static IConfig? s_dalConfig = new ConfigImplementation();

    /// <summary>
    /// Enums for menu navigation
    /// </summary>
    private enum MainMenu { Init = 1, Couriers, Orders, Deliveries, Config, Exit = 0 }
    private enum CrudMenu { Create = 1, Read, ReadAll, Update, Delete, Back = 0 }
    private enum ConfigMenu { ShowClock = 1, SetClock, ResetAll, Back = 0 }

    /// <summary>
    /// Main entry point of the application. Handles the main menu loop and global exception handling.
    /// </summary>
    static void Main(string[] args)
    {
        // עטיפה כללית ב-try/catch (כדרישה; Exception בסיסי מספיק בשלב זה)
        try
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.Title = "DalTest - Manual CLI (Stage 1)";

            while (true)
            {
                switch (ShowMainMenu())
                {
                    case MainMenu.Init:
                        DoInitialization();
                        Pause();
                        break;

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
        Console.WriteLine("\n-- Initialization (Stage 10 prerequisite) --");
        Initialization.Do(s_dalConfig, s_dalCourier, s_dalDelivery, s_dalOrder);
        Console.WriteLine("Done.");
        // דוגמת אימות קצרה:
        Console.WriteLine($"Couriers:  {s_dalCourier!.ReadAll().Count}");
        Console.WriteLine($"Orders:    {s_dalOrder!.ReadAll().Count}");
        Console.WriteLine($"Deliveries:{s_dalDelivery!.ReadAll().Count}");
    }

    /// <summary>
    /// Displays the main menu and returns the user's selection
    /// </summary>
    /// <returns>Selected menu option as MainMenu enum</returns>
    private static MainMenu ShowMainMenu()
    {
        Console.WriteLine(@"
================= MAIN MENU =================
1) Initialization (Stage 10 Do)
2) Couriers (CRUD)
3) Orders   (CRUD)
4) Deliveries (CRUD)
5) Config
0) Exit
---------------------------------------------");
        return (MainMenu)ReadInt("Choose: ", 0, 5);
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
0) Back
---------------------");
        return (CrudMenu)ReadInt("Choose: ", 0, 5);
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
1) Show Clock
2) Set Clock (yyyy-MM-dd HH:mm)
3) Reset (Config + clear all lists)
0) Back
--------------------");
            var choice = (ConfigMenu)ReadInt("Choose: ", 0, 3);
            if (choice == ConfigMenu.Back) return;

            try
            {
                switch (choice)
                {
                    case ConfigMenu.ShowClock:
                        Console.WriteLine($"Clock = {s_dalConfig!.Clock:yyyy-MM-dd HH:mm:ss}");
                        break;

                    case ConfigMenu.SetClock:
                        var s = ReadString("Enter new clock (yyyy-MM-dd HH:mm): ");
                        if (DateTime.TryParseExact(s, "yyyy-MM-dd HH:mm",
                                CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                        {
                            s_dalConfig!.Clock = dt;
                            Console.WriteLine("Clock updated.");
                        }
                        else Console.WriteLine("Invalid format.");
                        break;

                    case ConfigMenu.ResetAll:
                        Console.WriteLine("Resetting configuration & clearing lists...");
                        s_dalConfig!.Reset();
                        s_dalCourier!.DeleteAll();
                        s_dalOrder!.DeleteAll();
                        s_dalDelivery!.DeleteAll();
                        Console.WriteLine("Done.");
                        break;
                }
            }
            catch (Exception ex) { Console.WriteLine($"[ERROR] {ex.Message}"); }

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
                        s_dalCourier!.Create(c);
                        Console.WriteLine("Courier created.");
                        break;

                    case CrudMenu.Read:
                        {
                            int id = ReadInt("Id: ");
                            var found = s_dalCourier!.Read(id);
                            Console.WriteLine(found is null ? "Not found." : found.ToString());
                    }
                    break;

                    case CrudMenu.ReadAll:
                        foreach (var co in s_dalCourier!.ReadAll())
                            Console.WriteLine(co);
                        break;

                    case CrudMenu.Update:
                        {
                            int id = ReadInt("Id to update: ");
                            var old = s_dalCourier!.Read(id) ?? throw new Exception("Courier not found");
                            var updated = ReadCourierFromUser(old.Id); // שומר את ה-Id
                            s_dalCourier!.Update(updated);
                            Console.WriteLine("Courier updated.");
                        }
                        break;

                    case CrudMenu.Delete:
                        s_dalCourier!.Delete(ReadInt("Id to delete: "));
                        Console.WriteLine("Courier deleted.");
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
                        var o = ReadOrderFromUser(); // Id=0 → Auto-ID במימוש
                        s_dalOrder!.Create(o);
                        Console.WriteLine("Order created (auto-id).");
                        break;

                    case CrudMenu.Read:
                        {
                            int id = ReadInt("Id: ");
                            var found = s_dalOrder!.Read(id);
                            Console.WriteLine(found is null ? "Not found." : found.ToString());
                    }
                    break;

                    case CrudMenu.ReadAll:
                        foreach (var or in s_dalOrder!.ReadAll())
                            Console.WriteLine(or);
                        break;

                    case CrudMenu.Update:
                        {
                            int id = ReadInt("Id to update: ");
                            var old = s_dalOrder!.Read(id) ?? throw new Exception("Order not found");
                            var updated = ReadOrderFromUser(old.Id); // נשמור Id קיים
                            s_dalOrder!.Update(updated);
                            Console.WriteLine("Order updated.");
                        }
                        break;

                    case CrudMenu.Delete:
                        s_dalOrder!.Delete(ReadInt("Id to delete: "));
                        Console.WriteLine("Order deleted.");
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
                        s_dalDelivery!.Create(d);
                        Console.WriteLine("Delivery created (auto-id).");
                        break;

                    case CrudMenu.Read:
                        {
                            int id = ReadInt("Id: ");
                            var found = s_dalDelivery!.Read(id);
                            Console.WriteLine(found is null ? "Not found." : found.ToString());
                    }
                    break;

                    case CrudMenu.ReadAll:
                        foreach (var de in s_dalDelivery!.ReadAll())
                            Console.WriteLine(de);
                        break;

                    case CrudMenu.Update:
                        {
                            int id = ReadInt("Id to update: ");
                            var old = s_dalDelivery!.Read(id) ?? throw new Exception("Delivery not found");
                            var updated = ReadDeliveryFromUser(old.Id); // שומר Id
                            s_dalDelivery!.Update(updated);
                            Console.WriteLine("Delivery updated.");
                        }
                        break;

                    case CrudMenu.Delete:
                        s_dalDelivery!.Delete(ReadInt("Id to delete: "));
                        Console.WriteLine("Delivery deleted.");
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
                         ?? s_dalConfig!.Clock.AddYears(-1);

        int maxDist = ReadInt("MaxDistance (km): ", 1, 500);
        bool active = ReadBool("IsActive (y/n): ");
        string pwd = ReadString("Password (optional; empty=auto): ", allowEmpty: true);
        if (string.IsNullOrWhiteSpace(pwd)) pwd = $"pw{id % 1000:000}";

        return new Courier(id, name, phone, email, vType, start, maxDist, active) { Password = pwd };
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
        DateTime orderTime = ReadDateTime("OrderTime (yyyy-MM-dd HH:mm) [empty=Clock]: ", allowEmpty: true)
                             ?? s_dalConfig!.Clock;
        string? desc = ReadString("Description (optional): ", allowEmpty: true);

        return new Order(id, type, address, lat, lon, custName, custPhone, isBreakable, orderTime, string.IsNullOrWhiteSpace(desc) ? null : desc);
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
                         ?? s_dalConfig!.Clock;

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
            var s = Console.ReadLine();
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
                return v;
            Console.WriteLine("Invalid double. Use dot for decimals.");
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
        if (DateTime.TryParseExact(s, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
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
