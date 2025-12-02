using BlApi;
using BO;
using System.Globalization;

/// <summary>
/// Console application for testing the Business Logic (BL) layer implementation.
/// Provides a command-line interface for testing CRUD operations on Orders, Couriers, and Admin functions.
/// </summary>
internal class Program
{
    /// <summary>
    /// Business Logic interface for accessing all BL services
    /// </summary>
    static readonly IBl s_bl = Factory.Get();

    /// <summary>
    /// Main menu options enumeration
    /// </summary>
    private enum MainMenu { Orders = 1, Couriers, Admin, Exit = 0 }

    /// <summary>
    /// Order submenu options
    /// </summary>
    private enum OrderMenu
    {
        GetOrderSummary = 1,
        GetOrdersList,
        GetOrderDetails,
        AddOrder,
        UpdateOrderDetails,
        CancelOrder,
        DeleteOrder,
        ChooseOrderForTreatment,
        CompleteOrderHandling,
        GetClosedDeliveriesList,
        GetOpenOrdersForCourierSelection,
        Back = 0
    }

    /// <summary>
    /// Courier submenu options
    /// </summary>
    private enum CourierMenu
    {
        TryToEnterSystem = 1,
        GetAllCouriers,
        RequestCourier,
        AddCourier,
        UpdateCourier,
        DeleteCourier,
        ChangePassword,
        Back = 0
    }

    /// <summary>
    /// Admin submenu options
    /// </summary>
    private enum AdminMenu
    {
        ResetDB = 1,
        InitializeDB,
        GetClock,
        ForwardClock,
        GetConfig,
        SetConfig,
        Back = 0
    }

    /// <summary>
    /// Main entry point of the application. Handles the main menu loop.
    /// </summary>
    static void Main(string[] args)
    {
        Console.WriteLine("=== BL Test Application ===\n");

        while (true)
        {
            try
            {
                switch (ShowMainMenu())
                {
                    case MainMenu.Orders:
                        OrderMenuLoop();
                        break;

                    case MainMenu.Couriers:
                        CourierMenuLoop();
                        break;

                    case MainMenu.Admin:
                        AdminMenuLoop();
                        break;

                    case MainMenu.Exit:
                        Console.WriteLine("\nGoodbye!");
                        return;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[UNEXPECTED ERROR] {ex.GetType().Name}: {ex.Message}");
                if (ex.InnerException != null)
                    Console.WriteLine($"  Inner: {ex.InnerException.Message}");
                Pause();
            }
        }
    }

    #region Main Menu

    /// <summary>
    /// Displays the main menu and gets user selection
    /// </summary>
    private static MainMenu ShowMainMenu()
    {
        Console.WriteLine(@"
================= MAIN MENU =================
1) Orders
2) Couriers
3) Admin
0) Exit
---------------------------------------------");
        return (MainMenu)ReadInt("Choose: ", 0, 3);
    }

    #endregion

    #region Order Menu

    /// <summary>
    /// Handles the Order submenu loop
    /// </summary>
    private static void OrderMenuLoop()
    {
        while (true)
        {
            var choice = ShowOrderMenu();
            if (choice == OrderMenu.Back) return;

            try
            {
                switch (choice)
                {
                    case OrderMenu.GetOrderSummary:
                        DoGetOrderSummary();
                        break;

                    case OrderMenu.GetOrdersList:
                        DoGetOrdersList();
                        break;

                    case OrderMenu.GetOrderDetails:
                        DoGetOrderDetails();
                        break;

                    case OrderMenu.AddOrder:
                        DoAddOrder();
                        break;

                    case OrderMenu.UpdateOrderDetails:
                        DoUpdateOrderDetails();
                        break;

                    case OrderMenu.CancelOrder:
                        DoCancelOrder();
                        break;

                    case OrderMenu.DeleteOrder:
                        DoDeleteOrder();
                        break;

                    case OrderMenu.ChooseOrderForTreatment:
                        DoChooseOrderForTreatment();
                        break;

                    case OrderMenu.CompleteOrderHandling:
                        DoCompleteOrderHandling();
                        break;

                    case OrderMenu.GetClosedDeliveriesList:
                        DoGetClosedDeliveriesList();
                        break;

                    case OrderMenu.GetOpenOrdersForCourierSelection:
                        DoGetOpenOrdersForCourierSelection();
                        break;
                }
            }
            catch (BO.BlDoesNotExistException ex)
            {
                Console.WriteLine($"\n[ERROR - Does Not Exist] {ex.Message}");
                if (ex.InnerException != null)
                    Console.WriteLine($"  Inner: {ex.InnerException.Message}");
            }
            catch (BO.BlInvalidActionException ex)
            {
                Console.WriteLine($"\n[ERROR - Invalid Action] {ex.Message}");
                if (ex.InnerException != null)
                    Console.WriteLine($"  Inner: {ex.InnerException.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[ERROR] {ex.GetType().Name}: {ex.Message}");
                if (ex.InnerException != null)
                    Console.WriteLine($"  Inner: {ex.InnerException.Message}");
            }

            Pause();
        }
    }

    /// <summary>
    /// Displays the Order submenu
    /// </summary>
    private static OrderMenu ShowOrderMenu()
    {
        Console.WriteLine(@"
------------- ORDER MENU -------------
1)  Get Order Summary
2)  Get Orders List
3)  Get Order Details
4)  Add Order
5)  Update Order Details
6)  Cancel Order
7)  Delete Order
8)  Choose Order For Treatment
9)  Complete Order Handling
10) Get Closed Deliveries List
11) Get Open Orders For Courier Selection
0)  Back to Main Menu
--------------------------------------");
        return (OrderMenu)ReadInt("Choose: ", 0, 11);
    }

    private static void DoGetOrderSummary()
    {
        Console.WriteLine("\n--- Get Order Summary ---");
        int requesterId = ReadInt("Enter Requester ID: ");

        int[] summary = s_bl.Order.GetOrderSummary(requesterId);

        Console.WriteLine("\nOrder Summary (OrderStatus x ScheduleStatus):");
        Console.WriteLine("Index | OrderStatus | ScheduleStatus | Count");
        Console.WriteLine("------|-------------|----------------|------");

        var orderStatuses = Enum.GetValues<OrderStatus>();
        var scheduleStatuses = Enum.GetValues<ScheduleStatus>();

        int index = 0;
        foreach (var orderStatus in orderStatuses)
        {
            foreach (var scheduleStatus in scheduleStatuses)
            {
                Console.WriteLine($"{index,5} | {orderStatus,-11} | {scheduleStatus,-14} | {summary[index]}");
                index++;
            }
        }
    }

    private static void DoGetOrdersList()
    {
        Console.WriteLine("\n--- Get Orders List ---");
        int requesterId = ReadInt("Enter Requester ID: ");

        Console.WriteLine("\nFilter by? (0=None, 1=OrderId, 2=DeliveryId, 3=OrderType, 4=OrderStatus, 5=ScheduleStatus)");
        int filterChoice = ReadInt("Choose: ", 0, 5);

        OrderInListFilterBy? filterBy = filterChoice == 0 ? null : (OrderInListFilterBy)(filterChoice - 1);
        object? filterValue = null;

        if (filterBy.HasValue)
        {
            switch (filterBy.Value)
            {
                case OrderInListFilterBy.OrderId:
                case OrderInListFilterBy.DeliveryId:
                    filterValue = ReadInt("Enter ID value: ");
                    break;
                case OrderInListFilterBy.OrderType:
                    Console.WriteLine("OrderType: 0=Pots, 1=Pans, 2=Cutlery, 3=Glassware, 4=Textiles, 5=Electronics");
                    filterValue = (OrderType)ReadInt("Choose: ", 0, 5);
                    break;
                case OrderInListFilterBy.OrderStatus:
                    Console.WriteLine("OrderStatus: 0=Delivered, 1=Cancelled, 2=CustomerUnfound, 3=RefusedByCustomer, 4=DeliveryFailed");
                    filterValue = (OrderStatus)ReadInt("Choose: ", 0, 4);
                    break;
                case OrderInListFilterBy.ScheduleStatus:
                    Console.WriteLine("ScheduleStatus: 0=OnTime, 1=InRisk, 2=Late");
                    filterValue = (ScheduleStatus)ReadInt("Choose: ", 0, 2);
                    break;
            }
        }

        Console.WriteLine("\nSort by? (0=None, 1=OrderId, 2=DeliveryId, 3=OrderType, 4=AirDistance, 5=OrderStatus, 6=ScheduleStatus, 7=TimeLeft)");
        int sortChoice = ReadInt("Choose: ", 0, 7);
        OrderInListSortBy? sortBy = sortChoice == 0 ? null : (OrderInListSortBy)(sortChoice - 1);

        var orders = s_bl.Order.GetOrdersList(requesterId, filterBy, filterValue, sortBy);

        Console.WriteLine("\n--- Orders List ---");
        foreach (var order in orders)
        {
            Console.WriteLine(order);
        }
    }

    private static void DoGetOrderDetails()
    {
        Console.WriteLine("\n--- Get Order Details ---");
        int orderId = ReadInt("Enter Order ID: ");
        int requesterId = ReadInt("Enter Requester ID: ");

        var order = s_bl.Order.GetOrderDetails(orderId, requesterId);
        Console.WriteLine("\n--- Order Details ---");
        Console.WriteLine(order);
    }

    private static void DoAddOrder()
    {
        Console.WriteLine("\n--- Add Order ---");
        int requesterId = ReadInt("Enter Requester ID: ");

        var order = ReadOrderFromUser();
        s_bl.Order.AddOrder(order, requesterId);

        Console.WriteLine("Order added successfully.");
    }

    private static void DoUpdateOrderDetails()
    {
        Console.WriteLine("\n--- Update Order Details ---");
        int orderId = ReadInt("Enter Order ID to update: ");
        int requesterId = ReadInt("Enter Requester ID: ");

        // First get the existing order
        var existingOrder = s_bl.Order.GetOrderDetails(orderId, requesterId);
        Console.WriteLine("\n--- Current Order ---");
        Console.WriteLine(existingOrder);

        Console.WriteLine("\n--- Enter New Details ---");
        var updatedOrder = ReadOrderFromUser(orderId);

        s_bl.Order.UpdateOrderDetails(updatedOrder, requesterId);
        Console.WriteLine("Order updated successfully.");
    }

    private static void DoCancelOrder()
    {
        Console.WriteLine("\n--- Cancel Order ---");
        int orderId = ReadInt("Enter Order ID to cancel: ");
        int requesterId = ReadInt("Enter Requester ID: ");

        s_bl.Order.CancelOrder(orderId, requesterId);
        Console.WriteLine("Order cancelled successfully.");
    }

    private static void DoDeleteOrder()
    {
        Console.WriteLine("\n--- Delete Order ---");
        int orderId = ReadInt("Enter Order ID to delete: ");
        int requesterId = ReadInt("Enter Requester ID: ");

        s_bl.Order.DeleteOrder(orderId, requesterId);
        Console.WriteLine("Order deleted successfully.");
    }

    private static void DoChooseOrderForTreatment()
    {
        Console.WriteLine("\n--- Choose Order For Treatment ---");
        int requesterId = ReadInt("Enter Requester ID: ");
        int courierId = ReadInt("Enter Courier ID: ");
        int orderId = ReadInt("Enter Order ID: ");

        s_bl.Order.ChooseOrderForTreatment(requesterId, courierId, orderId);
        Console.WriteLine("Order assigned to courier successfully.");
    }

    private static void DoCompleteOrderHandling()
    {
        Console.WriteLine("\n--- Complete Order Handling ---");
        int requesterId = ReadInt("Enter Requester ID: ");
        int courierId = ReadInt("Enter Courier ID: ");
        int deliveryId = ReadInt("Enter Delivery ID: ");

        s_bl.Order.CompleteOrderHandling(requesterId, courierId, deliveryId);
        Console.WriteLine("Order handling completed successfully.");
    }

    private static void DoGetClosedDeliveriesList()
    {
        Console.WriteLine("\n--- Get Closed Deliveries List ---");
        int requesterId = ReadInt("Enter Requester ID: ");
        int courierId = ReadInt("Enter Courier ID: ");

        Console.WriteLine("\nFilter by OrderType? (y/n)");
        bool useFilter = ReadBool("Use filter: ");
        OrderType? filterByType = null;

        if (useFilter)
        {
            Console.WriteLine("OrderType: 0=Pots, 1=Pans, 2=Cutlery, 3=Glassware, 4=Textiles, 5=Electronics");
            filterByType = (OrderType)ReadInt("Choose: ", 0, 5);
        }

        Console.WriteLine("\nSort by? (0=None, 1=DeliveryId, 2=OrderId, 3=OrderType, 4=CourierType, 5=Distance, 6=Time, 7=Status)");
        int sortChoice = ReadInt("Choose: ", 0, 7);
        ClosedDeliveryInListSortBy? sortBy = sortChoice == 0 ? null : (ClosedDeliveryInListSortBy)(sortChoice - 1);

        var deliveries = s_bl.Order.GetClosedDeliveriesList(requesterId, courierId, filterByType, sortBy);

        Console.WriteLine("\n--- Closed Deliveries List ---");
        foreach (var delivery in deliveries)
        {
            Console.WriteLine(delivery);
        }
    }

    private static void DoGetOpenOrdersForCourierSelection()
    {
        Console.WriteLine("\n--- Get Open Orders For Courier Selection ---");
        int requesterId = ReadInt("Enter Requester ID: ");
        int courierId = ReadInt("Enter Courier ID: ");

        Console.WriteLine("\nFilter by OrderType? (y/n)");
        bool useFilter = ReadBool("Use filter: ");
        OrderType? filterByType = null;

        if (useFilter)
        {
            Console.WriteLine("OrderType: 0=Pots, 1=Pans, 2=Cutlery, 3=Glassware, 4=Textiles, 5=Electronics");
            filterByType = (OrderType)ReadInt("Choose: ", 0, 5);
        }

        Console.WriteLine("\nSort by? (0=None, 1=CourierId, 2=OrderId, 3=OrderType, 4=ActualDistance, 5=AirDistance, 6=IsBreakable, 7=ScheduleStatus, 8=ActualTimeEstimate)");
        int sortChoice = ReadInt("Choose: ", 0, 8);
        OpenOrderInListSortBy? sortBy = sortChoice == 0 ? null : (OpenOrderInListSortBy)(sortChoice - 1);

        var orders = s_bl.Order.GetOpenOrdersForCourierSelection(requesterId, courierId, filterByType, sortBy);

        Console.WriteLine("\n--- Open Orders List ---");
        foreach (var order in orders)
        {
            Console.WriteLine(order);
        }
    }

    private static BO.Order ReadOrderFromUser(int? fixedId = null)
    {
        return new BO.Order
        {
            OrderId = ReadInt("Order ID: "),
            OrderOpenTime = ReadDateTime("Order Open Time (yyyy-MM-dd HH:mm) [empty=now]: ", allowEmpty: true) ?? DateTime.Now,
            Address = ReadString("Address: "),
            Latitude = ReadDouble("Latitude: "),
            Longitude = ReadDouble("Longitude: "),
            Description = ReadString("Description (optional): ", allowEmpty: true),
            OrderType = (OrderType)ReadInt("OrderType (0=Pots, 1=Pans, 2=Cutlery, 3=Glassware, 4=Textiles, 5=Electronics): ", 0, 5),
            CustomerPhone = ReadString("Customer Phone: "),
            CustomerName = ReadString("Customer Name: "),
            IsBreakable = ReadBool("Is Breakable (y/n): "),
            Weight = ReadDouble("Weight (kg): ")
        };
    }

    #endregion

    #region Courier Menu

    /// <summary>
    /// Handles the Courier submenu loop
    /// </summary>
    private static void CourierMenuLoop()
    {
        while (true)
        {
            var choice = ShowCourierMenu();
            if (choice == CourierMenu.Back) return;

            try
            {
                switch (choice)
                {
                    case CourierMenu.TryToEnterSystem:
                        DoTryToEnterSystem();
                        break;

                    case CourierMenu.GetAllCouriers:
                        DoGetAllCouriers();
                        break;

                    case CourierMenu.RequestCourier:
                        DoRequestCourier();
                        break;

                    case CourierMenu.AddCourier:
                        DoAddCourier();
                        break;

                    case CourierMenu.UpdateCourier:
                        DoUpdateCourier();
                        break;

                    case CourierMenu.DeleteCourier:
                        DoDeleteCourier();
                        break;

                    case CourierMenu.ChangePassword:
                        DoChangePassword();
                        break;
                }
            }
            catch (BO.BlDoesNotExistException ex)
            {
                Console.WriteLine($"\n[ERROR - Does Not Exist] {ex.Message}");
                if (ex.InnerException != null)
                    Console.WriteLine($"  Inner: {ex.InnerException.Message}");
            }
            catch (BO.BlInvalidActionException ex)
            {
                Console.WriteLine($"\n[ERROR - Invalid Action] {ex.Message}");
                if (ex.InnerException != null)
                    Console.WriteLine($"  Inner: {ex.InnerException.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[ERROR] {ex.GetType().Name}: {ex.Message}");
                if (ex.InnerException != null)
                    Console.WriteLine($"  Inner: {ex.InnerException.Message}");
            }

            Pause();
        }
    }

    /// <summary>
    /// Displays the Courier submenu
    /// </summary>
    private static CourierMenu ShowCourierMenu()
    {
        Console.WriteLine(@"
----------- COURIER MENU -----------
1) Try To Enter System
2) Get All Couriers
3) Request Courier (Read by ID)
4) Add Courier
5) Update Courier
6) Delete Courier
7) Change Password
0) Back to Main Menu
------------------------------------");
        return (CourierMenu)ReadInt("Choose: ", 0, 7);
    }

    private static void DoTryToEnterSystem()
    {
        Console.WriteLine("\n--- Try To Enter System ---");
        int? userId = ReadInt("Enter User ID: ");
        string? password = ReadString("Enter Password: ");

        string result = s_bl.Courier.TryToEnterTheSystem(userId, password);
        Console.WriteLine($"\nResult: {result}");
    }

    private static void DoGetAllCouriers()
    {
        Console.WriteLine("\n--- Get All Couriers ---");
        int userId = ReadInt("Enter User ID: ");

        Console.WriteLine("\nFilter by IsActive? (0=No filter, 1=Active only, 2=Inactive only)");
        int activeChoice = ReadInt("Choose: ", 0, 2);
        bool? isActive = activeChoice == 0 ? null : activeChoice == 1;

        Console.WriteLine("\nSort by? (0=None, 1=CourierId, 2=CourierName, 3=VehicleType, 4=IsActive, 5=DeliveriesOnTime, 6=DeliveriesLate, 7=OrderInDelivery)");
        int sortChoice = ReadInt("Choose: ", 0, 7);
        CourierInListSortBy? sortBy = sortChoice == 0 ? null : (CourierInListSortBy)(sortChoice - 1);

        var couriers = s_bl.Courier.GetAllCouriers(userId, isActive, sortBy);

        Console.WriteLine("\n--- Couriers List ---");
        foreach (var courier in couriers)
        {
            Console.WriteLine(courier);
        }
    }

    private static void DoRequestCourier()
    {
        Console.WriteLine("\n--- Request Courier ---");
        int requesterId = ReadInt("Enter Requester ID: ");
        int courierId = ReadInt("Enter Courier ID: ");

        var courier = s_bl.Courier.RequestCourier(requesterId, courierId);

        Console.WriteLine("\n--- Courier Details ---");
        Console.WriteLine(courier);
    }

    private static void DoAddCourier()
    {
        Console.WriteLine("\n--- Add Courier ---");
        int requesterId = ReadInt("Enter Requester ID: ");

        var courier = ReadCourierFromUser();
        s_bl.Courier.AddCourier(requesterId, courier);

        Console.WriteLine("Courier added successfully.");
    }

    private static void DoUpdateCourier()
    {
        Console.WriteLine("\n--- Update Courier ---");
        int requesterId = ReadInt("Enter Requester ID: ");
        int courierId = ReadInt("Enter Courier ID to update: ");

        // First get the existing courier
        var existingCourier = s_bl.Courier.RequestCourier(requesterId, courierId);
        Console.WriteLine("\n--- Current Courier ---");
        Console.WriteLine(existingCourier);

        Console.WriteLine("\n--- Enter New Details ---");
        var updatedCourier = ReadCourierFromUser(courierId);

        s_bl.Courier.UpdateCourier(requesterId, updatedCourier);
        Console.WriteLine("Courier updated successfully.");
    }

    private static void DoDeleteCourier()
    {
        Console.WriteLine("\n--- Delete Courier ---");
        int requesterId = ReadInt("Enter Requester ID: ");
        int courierId = ReadInt("Enter Courier ID to delete: ");

        s_bl.Courier.DeleteCourier(requesterId, courierId);
        Console.WriteLine("Courier deleted successfully.");
    }

    private static void DoChangePassword()
    {
        Console.WriteLine("\n--- Change Password ---");
        int courierId = ReadInt("Enter Courier ID: ");
        string? newPassword = ReadString("Enter New Password: ");

        s_bl.Courier.ChangePassword(courierId, newPassword);
        Console.WriteLine("Password changed successfully.");
    }

    private static BO.Courier ReadCourierFromUser(int? fixedId = null)
    {
        return new BO.Courier
        {
            Id = fixedId ?? ReadInt("Courier ID: "),
            Name = ReadString("Full Name: "),
            Phone = ReadString("Phone: "),
            Email = ReadString("Email: "),
            Password = ReadString("Password: "),
            VehicleType = (VehicleType)ReadInt("VehicleType (0=Bike, 1=Motorcycle, 2=Car, 3=Truck): ", 0, 3),
            StartWorkTime = ReadDateTime("Start Work Time (yyyy-MM-dd HH:mm) [empty=now]: ", allowEmpty: true) ?? DateTime.Now,
            MaxDistance = ReadNullableDouble("Max Distance (km, empty=null): "),
            IsActive = ReadBool("Is Active (y/n): ")
        };
    }

    #endregion

    #region Admin Menu

    /// <summary>
    /// Handles the Admin submenu loop
    /// </summary>
    private static void AdminMenuLoop()
    {
        while (true)
        {
            var choice = ShowAdminMenu();
            if (choice == AdminMenu.Back) return;

            try
            {
                switch (choice)
                {
                    case AdminMenu.ResetDB:
                        DoResetDB();
                        break;

                    case AdminMenu.InitializeDB:
                        DoInitializeDB();
                        break;

                    case AdminMenu.GetClock:
                        DoGetClock();
                        break;

                    case AdminMenu.ForwardClock:
                        DoForwardClock();
                        break;

                    case AdminMenu.GetConfig:
                        DoGetConfig();
                        break;

                    case AdminMenu.SetConfig:
                        DoSetConfig();
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[ERROR] {ex.GetType().Name}: {ex.Message}");
                if (ex.InnerException != null)
                    Console.WriteLine($"  Inner: {ex.InnerException.Message}");
            }

            Pause();
        }
    }

    /// <summary>
    /// Displays the Admin submenu
    /// </summary>
    private static AdminMenu ShowAdminMenu()
    {
        Console.WriteLine(@"
----------- ADMIN MENU -----------
1) Reset DB
2) Initialize DB
3) Get Clock
4) Forward Clock
5) Get Configuration
6) Set Configuration
0) Back to Main Menu
-----------------------------------");
        return (AdminMenu)ReadInt("Choose: ", 0, 6);
    }

    private static void DoResetDB()
    {
        Console.WriteLine("\n--- Reset Database ---");
        Console.WriteLine("WARNING: This will delete all data!");
        bool confirm = ReadBool("Are you sure? (y/n): ");

        if (confirm)
        {
            s_bl.Admin.ResetDB();
            Console.WriteLine("Database reset successfully.");
        }
        else
        {
            Console.WriteLine("Reset cancelled.");
        }
    }

    private static void DoInitializeDB()
    {
        Console.WriteLine("\n--- Initialize Database ---");
        s_bl.Admin.InitializeDB();
        Console.WriteLine("Database initialized successfully with sample data.");
    }

    private static void DoGetClock()
    {
        Console.WriteLine("\n--- Get System Clock ---");
        DateTime clock = s_bl.Admin.GetClock();
        Console.WriteLine($"Current System Time: {clock:yyyy-MM-dd HH:mm:ss}");
    }

    private static void DoForwardClock()
    {
        Console.WriteLine("\n--- Forward Clock ---");
        Console.WriteLine("Time Unit: 0=MINUTE, 1=HOUR, 2=DAY, 3=MONTH, 4=YEAR");
        var unit = (TimeUnit)ReadInt("Choose: ", 0, 4);

        s_bl.Admin.ForwardClock(unit);
        Console.WriteLine($"Clock advanced by one {unit}.");
        Console.WriteLine($"New time: {s_bl.Admin.GetClock():yyyy-MM-dd HH:mm:ss}");
    }

    private static void DoGetConfig()
    {
        Console.WriteLine("\n--- Get Configuration ---");
        var config = s_bl.Admin.GetConfig();

        Console.WriteLine("\n--- System Configuration ---");
        Console.WriteLine($"Manager ID: {config.ManagerId}");
        Console.WriteLine($"Manager Password: {config.ManagerPassword}");
        Console.WriteLine($"Company Address: {config.CompanyAddress ?? "Not set"}");
        Console.WriteLine($"Max Air Distance: {config.MaxAirDistanceKm?.ToString() ?? "Not set"} km");
        Console.WriteLine($"Car Average Speed: {config.CarAverageSpeedKmh} km/h");
        Console.WriteLine($"Motorcycle Average Speed: {config.MotorcycleAverageSpeedKmh} km/h");
        Console.WriteLine($"Bicycle Average Speed: {config.BicycleAverageSpeedKmh} km/h");
        Console.WriteLine($"Truck Average Speed: {config.TruckAverageSpeedKmh} km/h");
        Console.WriteLine($"Max Supply Range: {config.MaxSupplyRange}");
        Console.WriteLine($"Risk Range: {config.RiskRange}");
        Console.WriteLine($"Inactivity Range: {config.InactivityRange}");
    }

    private static void DoSetConfig()
    {
        Console.WriteLine("\n--- Set Configuration ---");
        Console.WriteLine("Enter new configuration values:");

        var config = new BO.Config
        {
            ManagerId = ReadInt("Manager ID: "),
            ManagerPassword = ReadString("Manager Password: "),
            CompanyAddress = ReadString("Company Address (optional): ", allowEmpty: true),
            MaxAirDistanceKm = ReadNullableDouble("Max Air Distance (km, empty=null): "),
            CarAverageSpeedKmh = ReadDouble("Car Average Speed (km/h): "),
            MotorcycleAverageSpeedKmh = ReadDouble("Motorcycle Average Speed (km/h): "),
            BicycleAverageSpeedKmh = ReadDouble("Bicycle Average Speed (km/h): "),
            TruckAverageSpeedKmh = ReadDouble("Truck Average Speed (km/h): "),
            MaxSupplyRange = TimeSpan.FromHours(ReadDouble("Max Supply Range (hours): ")),
            RiskRange = TimeSpan.FromHours(ReadDouble("Risk Range (hours): ")),
            InactivityRange = TimeSpan.FromDays(ReadDouble("Inactivity Range (days): "))
        };

        s_bl.Admin.SetConfig(config);
        Console.WriteLine("Configuration updated successfully.");
    }

    #endregion

    #region Input Helper Methods

    /// <summary>
    /// Reads an integer from console with validation
    /// </summary>
    private static int ReadInt(string prompt, int? min = null, int? max = null)
    {
        while (true)
        {
            Console.Write(prompt);
            if (int.TryParse(Console.ReadLine(), out int value))
            {
                if (min.HasValue && value < min.Value)
                {
                    Console.WriteLine($"Value must be at least {min}. Try again.");
                    continue;
                }
                if (max.HasValue && value > max.Value)
                {
                    Console.WriteLine($"Value must be at most {max}. Try again.");
                    continue;
                }
                return value;
            }
            Console.WriteLine("Invalid integer. Try again.");
        }
    }

    /// <summary>
    /// Reads a double from console with validation
    /// </summary>
    private static double ReadDouble(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            if (double.TryParse(Console.ReadLine(), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
            {
                return value;
            }
            Console.WriteLine("Invalid number. Try again.");
        }
    }

    /// <summary>
    /// Reads an optional double from console
    /// </summary>
    private static double? ReadNullableDouble(string prompt)
    {
        Console.Write(prompt);
        var input = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(input))
            return null;

        if (double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
            return value;

        Console.WriteLine("Invalid number, treating as null.");
        return null;
    }

    /// <summary>
    /// Reads a DateTime from console with optional empty input
    /// </summary>
    private static DateTime? ReadDateTime(string prompt, bool allowEmpty = false)
    {
        Console.Write(prompt);
        var input = Console.ReadLine();

        if (allowEmpty && string.IsNullOrWhiteSpace(input))
            return null;

        if (DateTime.TryParse(input, out DateTime value))
            return value;

        Console.WriteLine("Invalid datetime format. Try again.");
        return ReadDateTime(prompt, allowEmpty);
    }

    /// <summary>
    /// Reads a string from console
    /// </summary>
    private static string ReadString(string prompt, bool allowEmpty = false)
    {
        while (true)
        {
            Console.Write(prompt);
            var input = Console.ReadLine() ?? "";

            if (!allowEmpty && string.IsNullOrWhiteSpace(input))
            {
                Console.WriteLine("Input cannot be empty. Try again.");
                continue;
            }

            return input;
        }
    }

    /// <summary>
    /// Reads a boolean value from console
    /// </summary>
    private static bool ReadBool(string prompt)
    {
        Console.Write(prompt);
        var input = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
        return input == "y" || input == "yes" || input == "true" || input == "1";
    }

    /// <summary>
    /// Pauses execution until user presses Enter
    /// </summary>
    private static void Pause()
    {
        Console.WriteLine("\nPress Enter to continue...");
        Console.ReadLine();
    }

    #endregion
}
