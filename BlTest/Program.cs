using System;
using System.Collections.Generic;
using System.Linq;
using BlApi;
using BO;
using Helpers;

namespace BlTest
{
    internal class Program
    {
        private static readonly IBl s_bl = Factory.Get();

        private enum MainMenu
        {
            Exit = 0,
            Admin = 1,
            Couriers,
            Orders,
            Deliveries
        }

        static void Main()
        {
            while (true)
            {
                Console.WriteLine("==== BL Test Main Menu ====");
                Console.WriteLine("0 - Exit");
                Console.WriteLine("1 - Admin actions");
                Console.WriteLine("2 - Courier actions");
                Console.WriteLine("3 - Order actions");
                Console.WriteLine("4 - Delivery-related actions (via orders)");
                Console.Write("Enter your choice: ");

                if (!int.TryParse(Console.ReadLine(), out int choice))
                {
                    Console.WriteLine("Invalid input. Please enter a number.");
                    Console.WriteLine();
                    continue;
                }

                if ((MainMenu)choice == MainMenu.Exit)
                    return;

                try
                {
                    switch ((MainMenu)choice)
                    {
                        case MainMenu.Admin:
                            AdminMenu();
                            break;
                        case MainMenu.Couriers:
                            CourierMenu();
                            break;
                        case MainMenu.Orders:
                            OrderMenu();
                            break;
                        case MainMenu.Deliveries:
                            DeliveryMenu();
                            break;
                        default:
                            Console.WriteLine("Unknown option.");
                            break;
                    }
                }
                catch (BlException ex)
                {
                    Console.WriteLine($"BL ERROR: {ex.Message}");
                    if (ex.InnerException != null)
                        Console.WriteLine($"Inner: {ex.InnerException.Message}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"GENERAL ERROR: {ex.Message}");
                }

                Console.WriteLine();
            }
        }

        // ===========================
        // Admin menu
        // ===========================
        private static void AdminMenu()
        {
            while (true)
            {
                Console.WriteLine("---- Admin Menu ----");
                Console.WriteLine("0 - Back to main menu");
                Console.WriteLine("1 - Initialize DB");
                Console.WriteLine("2 - Reset DB");
                Console.WriteLine("3 - Show current clock");
                Console.WriteLine("4 - Forward clock");
                Console.WriteLine("5 - Show configuration");
                Console.WriteLine("6 - Set configuration (no changes, just pass-through)");
                Console.Write("Enter your choice: ");

                if (!int.TryParse(Console.ReadLine(), out int choice))
                {
                    Console.WriteLine("Invalid input.");
                    continue;
                }

                if (choice == 0)
                    return;

                try
                {
                    switch (choice)
                    {
                        case 1:
                            s_bl.Admin.InitializeDB();
                            Console.WriteLine("DB initialized.");
                            break;

                        case 2:
                            s_bl.Admin.ResetDB();
                            Console.WriteLine("DB reset.");
                            break;

                        case 3:
                            Console.WriteLine($"Current clock: {s_bl.Admin.GetClock()}");
                            break;

                        case 4:
                            Console.WriteLine("Choose time unit to forward:");
                            foreach (var name in Enum.GetNames(typeof(TimeUnit)))
                                Console.WriteLine($"- {name}");
                            var unit = ReadEnum<TimeUnit>("TimeUnit: ");
                            s_bl.Admin.ForwardClock(unit);
                            Console.WriteLine("Clock forwarded.");
                            break;

                        case 5:
                            var cfg = s_bl.Admin.GetConfig();
                            Console.WriteLine("Current configuration:");
                            Console.WriteLine(cfg);
                            break;

                        case 6:
                            // Simple harness: get current config and send it back as-is.
                            // You can later extend this method to really edit fields.
                            var current = s_bl.Admin.GetConfig();
                            s_bl.Admin.SetConfig(current);
                            Console.WriteLine("Configuration sent back to BL (no changes applied in this harness).");
                            break;

                        default:
                            Console.WriteLine("Unknown option.");
                            break;
                    }
                }
                catch (BlException ex)
                {
                    Console.WriteLine($"BL ERROR: {ex.Message}");
                    if (ex.InnerException != null)
                        Console.WriteLine($"Inner: {ex.InnerException.Message}");
                }

                Console.WriteLine();
            }
        }

        // ===========================
        // Courier menu
        // ===========================
        private static void CourierMenu()
        {
            while (true)
            {
                Console.WriteLine("---- Courier Menu ----");
                Console.WriteLine("0 - Back");
                Console.WriteLine("1 - Try to enter the system");
                Console.WriteLine("2 - Get all couriers");
                Console.WriteLine("3 - Get courier by ID");
                Console.WriteLine("4 - Add courier");
                Console.WriteLine("5 - Update courier");
                Console.WriteLine("6 - Delete courier");
                Console.Write("Enter your choice: ");

                if (!int.TryParse(Console.ReadLine(), out int choice))
                {
                    Console.WriteLine("Invalid input.");
                    continue;
                }

                if (choice == 0)
                    return;

                try
                {
                    switch (choice)
                    {
                        case 1:
                            string? userName = ReadString("User name (or leave empty): ");
                            int? password = ReadNullableInt("Password (or empty): ");
                            string result = s_bl.Courier.TryToEnterTheSystem(userName, password);
                            Console.WriteLine($"Login result: {result}");
                            break;

                        case 2:
                            int userIdForList = ReadInt("Requester ID (userId): ");
                            bool? isActive = ReadNullableBool("Filter by active? (y/n/empty for all): ");
                            // For simplicity we do not use sorting here; pass null.
                            IEnumerable<CourierInList> couriers =
                                s_bl.Courier.GetAllCouriers(userIdForList, isActive, null);
                            foreach (var c in couriers)
                                Console.WriteLine(c);
                            break;

                        case 3:
                            int requesterIdForSingle = ReadInt("Requester ID: ");
                            int courierId = ReadInt("Courier ID: ");
                            var courier = s_bl.Courier.RequestCourier(requesterIdForSingle, courierId);
                            Console.WriteLine(courier);
                            break;

                        case 4:
                            int addRequesterId = ReadInt("Requester ID: ");
                            var newCourier = ReadCourierFromUser(isNew: true);
                            s_bl.Courier.AddCourier(addRequesterId, newCourier);
                            Console.WriteLine("Courier added.");
                            break;

                        case 5:
                            int updateRequesterId = ReadInt("Requester ID: ");
                            var updatedCourier = ReadCourierFromUser(isNew: false);
                            s_bl.Courier.UpdateCourier(updateRequesterId, updatedCourier);
                            Console.WriteLine("Courier updated.");
                            break;

                        case 6:
                            int deleteRequesterId = ReadInt("Requester ID: ");
                            int deleteCourierId = ReadInt("Courier ID to delete: ");
                            s_bl.Courier.DeleteCourier(deleteRequesterId, deleteCourierId);
                            Console.WriteLine("Courier deleted.");
                            break;

                        default:
                            Console.WriteLine("Unknown option.");
                            break;
                    }
                }
                catch (BlException ex)
                {
                    Console.WriteLine($"BL ERROR: {ex.Message}");
                    if (ex.InnerException != null)
                        Console.WriteLine($"Inner: {ex.InnerException.Message}");
                }

                Console.WriteLine();
            }
        }

        private static Courier ReadCourierFromUser(bool isNew)
        {
            var courier = new Courier
            {
                Id = ReadInt(isNew ? "Courier ID: " : "Existing courier ID: "),
                StartWorkTime = ReadDateTime("Start work time (yyyy-MM-dd HH:mm): ")
            };

            courier.Name = ReadString("Name: ");
            courier.Phone = ReadString("Phone: ");
            courier.Email = ReadString("Email: ");
            courier.Password = ReadString("Password: ");

            Console.WriteLine("Vehicle type options:");
            foreach (var name in Enum.GetNames(typeof(VehicleType)))
                Console.WriteLine($"- {name}");
            courier.VehicleType = ReadEnum<VehicleType>("Vehicle type: ");

            courier.IsActive = ReadBool("Is active? (y/n): ");
            courier.MaxDistance = ReadNullableDouble("Max distance (km, or empty): ");

            // These are summary fields; they can stay 0 for creation/update.
            courier.AmountOfDeliveriesMade = 0;
            courier.AmountOfDeliveriesMadeLate = 0;
            courier.CourierOrderInProgress = null;

            return courier;
        }

        // ===========================
        // Order menu
        // ===========================
        private static void OrderMenu()
        {
            while (true)
            {
                Console.WriteLine("---- Order Menu ----");
                Console.WriteLine("0 - Back");
                Console.WriteLine("1 - Get order by ID");
                Console.WriteLine("2 - Get orders list (all)");
                Console.WriteLine("3 - Add order");
                Console.WriteLine("4 - Update order details");
                Console.WriteLine("5 - Cancel order");
                Console.WriteLine("6 - Delete order");
                Console.WriteLine("7 - Choose order for treatment");
                Console.WriteLine("8 - Complete order handling");
                Console.WriteLine("9 - Show order summary array");
                Console.Write("Enter your choice: ");

                if (!int.TryParse(Console.ReadLine(), out int choice))
                {
                    Console.WriteLine("Invalid input.");
                    continue;
                }

                if (choice == 0)
                    return;

                try
                {
                    switch (choice)
                    {
                        case 1:
                            int requesterId1 = ReadInt("Requester ID: ");
                            int orderId1 = ReadInt("Order ID: ");
                            var order = s_bl.Order.GetOrderDetails(orderId1, requesterId1);
                            Console.WriteLine(order);
                            break;

                        case 2:
                            int requesterId2 = ReadInt("Requester ID: ");
                            // Simple harness: no filtering or sorting, pass nulls.
                            var ordersList =
                                s_bl.Order.GetOrdersList(requesterId2, null, null, null);
                            foreach (var o in ordersList)
                                Console.WriteLine(o);
                            break;

                        case 3:
                            int requesterId3 = ReadInt("Requester ID: ");
                            var newOrder = ReadOrderFromUser(isNew: true);
                            s_bl.Order.AddOrder(newOrder, requesterId3);
                            Console.WriteLine("Order added.");
                            break;

                        case 4:
                            int requesterId4 = ReadInt("Requester ID: ");
                            var orderToUpdate = ReadOrderFromUser(isNew: false);
                            s_bl.Order.UpdateOrderDetails(orderToUpdate, requesterId4);
                            Console.WriteLine("Order updated.");
                            break;

                        case 5:
                            int requesterId5 = ReadInt("Requester ID: ");
                            int cancelOrderId = ReadInt("Order ID to cancel: ");
                            s_bl.Order.CancelOrder(cancelOrderId, requesterId5);
                            Console.WriteLine("Order cancelled.");
                            break;

                        case 6:
                            int requesterId6 = ReadInt("Requester ID: ");
                            int deleteOrderId = ReadInt("Order ID to delete: ");
                            s_bl.Order.DeleteOrder(deleteOrderId, requesterId6);
                            Console.WriteLine("Order deleted.");
                            break;

                        case 7:
                            int requesterId7 = ReadInt("Requester ID: ");
                            int courierId = ReadInt("Courier ID: ");
                            int orderIdToTreat = ReadInt("Order ID to choose for treatment: ");
                            s_bl.Order.ChooseOrderForTreatment(requesterId7, courierId, orderIdToTreat);
                            Console.WriteLine("Order chosen for treatment.");
                            break;

                        case 8:
                            int requesterId8 = ReadInt("Requester ID: ");
                            int courierIdForComplete = ReadInt("Courier ID: ");
                            int deliveryIdForComplete = ReadInt("Delivery ID: ");
                            s_bl.Order.CompleteOrderHandling(requesterId8, courierIdForComplete, deliveryIdForComplete);
                            Console.WriteLine("Order handling completed.");
                            break;

                        case 9:
                            int requesterId9 = ReadInt("Requester ID: ");
                            int[] summary = s_bl.Order.GetOrderSummary(requesterId9);
                            Console.WriteLine("Order summary array:");
                            Console.WriteLine(string.Join(", ", summary));
                            break;

                        default:
                            Console.WriteLine("Unknown option.");
                            break;
                    }
                }
                catch (BlException ex)
                {
                    Console.WriteLine($"BL ERROR: {ex.Message}");
                    if (ex.InnerException != null)
                        Console.WriteLine($"Inner: {ex.InnerException.Message}");
                }

                Console.WriteLine();
            }
        }

        private static Order ReadOrderFromUser(bool isNew)
        {
            var order = new Order
            {
                OrderId = ReadInt(isNew ? "Order ID: " : "Existing order ID: "),
                OrderOpenTime = DateTime.Now
            };

            order.Address = ReadString("Address: ");
            order.Description = ReadString("Description: ");
            order.CustomerName = ReadString("Customer name: ");
            order.CustomerPhone = ReadString("Customer phone: ");
            order.IsBreakable = ReadBool("Is breakable? (y/n): ");
            order.Weight = ReadDouble("Weight (kg): ");

            Console.WriteLine("Order type options:");
            foreach (var name in Enum.GetNames(typeof(OrderType)))
                Console.WriteLine($"- {name}");
            order.OrderType = ReadEnum<OrderType>("Order type: ");

            // Optional fields – leave default / zero
            order.Latitude = 0;
            order.Longitude = 0;
            order.AirDistance = 0;
            order.EstimateDeliveryTime = null;
            order.MaxDeliveryTime = null;
            order.TimeLeft = TimeSpan.Zero;
            order.DeliveriesOfThisOrder = new List<DeliveryPerOrderInList>();
            order.OrderStatus = OrderStatus.Delivered;
            order.ScheduleStatus = ScheduleStatus.OnTime;

            return order;
        }

        // ===========================
        // Delivery-related menu
        // (via IOrder methods)
        // ===========================
        private static void DeliveryMenu()
        {
            while (true)
            {
                Console.WriteLine("---- Delivery Menu ----");
                Console.WriteLine("0 - Back");
                Console.WriteLine("1 - Get closed deliveries list");
                Console.WriteLine("2 - Get open orders list for courier selection");
                Console.Write("Enter your choice: ");

                if (!int.TryParse(Console.ReadLine(), out int choice))
                {
                    Console.WriteLine("Invalid input.");
                    continue;
                }

                if (choice == 0)
                    return;

                try
                {
                    switch (choice)
                    {
                        case 1:
                            {
                                int requesterId = ReadInt("Requester ID: ");
                                int courierId = ReadInt("Courier ID: ");
                                Console.WriteLine("Filter by order type? (empty = all)");
                                var type = ReadNullableEnum<OrderType>("Order type (or empty): ");
                                // For simplicity: no sorting (null)
                                var closedList = s_bl.Order.GetClosedDeliveriesList(
                                    requesterId,
                                    courierId,
                                    type,
                                    null);
                                foreach (var d in closedList)
                                    Console.WriteLine(d);
                                break;
                            }

                        case 2:
                            {
                                int requesterId = ReadInt("Requester ID: ");
                                int courierId = ReadInt("Courier ID: ");
                                bool onlyWithinMax = ReadBool("Only within personal max distance? (y/n): ");
                                // For simplicity: no sorting (null)
                                var openList = s_bl.Order.GetOpenOrdersForCourierSelection(
                                    requesterId,
                                    courierId,
                                    onlyWithinMax,
                                    null);
                                foreach (var o in openList)
                                    Console.WriteLine(o);
                                break;
                            }

                        default:
                            Console.WriteLine("Unknown option.");
                            break;
                    }
                }
                catch (BlException ex)
                {
                    Console.WriteLine($"BL ERROR: {ex.Message}");
                    if (ex.InnerException != null)
                        Console.WriteLine($"Inner: {ex.InnerException.Message}");
                }

                Console.WriteLine();
            }
        }

        // ===========================
        // Helper input methods
        // ===========================
        private static int ReadInt(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                if (int.TryParse(Console.ReadLine(), out int value))
                    return value;

                Console.WriteLine("Invalid integer. Please try again.");
            }
        }

        private static int? ReadNullableInt(string prompt)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input))
                return null;

            if (int.TryParse(input, out int value))
                return value;

            Console.WriteLine("Invalid integer. Ignoring and returning null.");
            return null;
        }

        private static double ReadDouble(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                if (double.TryParse(Console.ReadLine(), out double value))
                    return value;

                Console.WriteLine("Invalid double. Please try again.");
            }
        }

        private static double? ReadNullableDouble(string prompt)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input))
                return null;

            if (double.TryParse(input, out double value))
                return value;

            Console.WriteLine("Invalid double. Ignoring and returning null.");
            return null;
        }

        private static bool ReadBool(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();
                if (string.Equals(input, "y", StringComparison.OrdinalIgnoreCase))
                    return true;
                if (string.Equals(input, "n", StringComparison.OrdinalIgnoreCase))
                    return false;

                Console.WriteLine("Please enter 'y' or 'n'.");
            }
        }

        private static bool? ReadNullableBool(string prompt)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input))
                return null;

            if (string.Equals(input, "y", StringComparison.OrdinalIgnoreCase))
                return true;
            if (string.Equals(input, "n", StringComparison.OrdinalIgnoreCase))
                return false;

            Console.WriteLine("Invalid input, returning null.");
            return null;
        }

        private static string ReadString(string prompt)
        {
            Console.Write(prompt);
            return Console.ReadLine() ?? string.Empty;
        }

        private static DateTime ReadDateTime(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                if (DateTime.TryParse(Console.ReadLine(), out DateTime value))
                    return value;

                Console.WriteLine("Invalid DateTime. Please try again (e.g. 2025-12-01 13:45).");
            }
        }

        private static T ReadEnum<T>(string prompt) where T : struct, Enum
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();
                if (Enum.TryParse<T>(input, ignoreCase: true, out var value))
                    return value;

                Console.WriteLine("Invalid enum value. Please try again.");
            }
        }

        private static T? ReadNullableEnum<T>(string prompt) where T : struct, Enum
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input))
                return null;

            if (Enum.TryParse<T>(input, ignoreCase: true, out var value))
                return value;

            Console.WriteLine("Invalid enum value. Returning null.");
            return null;
        }
    }
}
