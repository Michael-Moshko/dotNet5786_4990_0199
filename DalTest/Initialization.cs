// Initialization.cs
// Stage 1 data seeding for Config, Couriers, Orders, Deliveries.
// The code is written to be easy to read/extend by beginners.

using System;
using System.Collections.Generic;
using System.Linq;
using DalApi;
using DO;

namespace Dal // <-- keep the same namespace used by your DAL layer
{
    public static class Initialization
    {
        // === DAL interface fields (wired in Do(...)) ===
        private static ICourier? s_dalCourier;   // CRUD for couriers
        private static IOrder? s_dalOrder;     // CRUD for orders
        private static IDelivery? s_dalDelivery; // CRUD for deliveries
        private static IConfig? s_dalConfig;    // Config proxy (Clock, Address, etc.)

        // === Random helper ===
        private static readonly Random s_rand = new();

        // === Constants for random IDs & phones (tweak if needed) ===
        private const int MIN_ID = 200_000_000; // example range for personal-like IDs
        private const int MAX_ID = 400_000_000;

        // === Public entry point ===
        // The upper layer should call this once to seed all lists.
        // IMPORTANT: DAL implementations should handle auto-increment IDs when Id==0 (for Order/Delivery).
        public static void Do(ICourier dalCourier, IOrder dalOrder, IDelivery dalDelivery, IConfig dalConfig)
        {
            // Wire the interfaces
            s_dalCourier = dalCourier;
            s_dalOrder = dalOrder;
            s_dalDelivery = dalDelivery;
            s_dalConfig = dalConfig;

            // 1) Seed Config FIRST (Clock, Address, center lat/lon, ranges, etc.)
            seedConfig();

            // 2) Create core data
            createCouriers();   // ≥ 20 couriers
            createOrders();     // ≥ 50 orders (addresses near company)
            createDeliveries(); // deliveries referencing the above

            // Done.
        }

        // =========================
        //  CONFIG (manual seeding)
        // =========================
        private static void seedConfig()
        {
            // Use a stable "system clock" snapshot for all generated times
            // (you can choose any "now" you want for testing; here we keep whatever is set in Config).
            // Make sure to always take time from s_dalConfig.Clock (not DateTime.Now)!
            if (s_dalConfig == null) throw new InvalidOperationException("Config DAL is not wired.");

            // Company basics
            s_dalConfig.ManagerId = 301234567;            // any fixed manager ID you want
            s_dalConfig.ManagerPassword = "admin123";     // simple placeholder (NOT for production)
            s_dalConfig.CompanyAddress = "Jaffa St 100, Jerusalem, Israel";

            // Company coordinates (approx.) — Jaffa St 100, Jerusalem (near Mahane Yehuda area).
            s_dalConfig.Latitude = 31.7835;  // ~ north-south
            s_dalConfig.Longitude = 35.2160;  // ~ east-west

            // Delivery policy
            s_dalConfig.MaxAirDistanceKm = 70.0; // as requested

            // Average speeds (rough defaults; you can tune)
            s_dalConfig.BicycleAverageSpeedKmh = 15.0;
            s_dalConfig.MotorcycleAverageSpeedKmh = 45.0;
            s_dalConfig.CarAverageSpeedKmh = 50.0;
            s_dalConfig.TruckAverageSpeedKmh = 40.0;

            // Time ranges (examples)
            s_dalConfig.MaxSupplyRange = TimeSpan.FromHours(6); // max target window
            s_dalConfig.RiskRange = TimeSpan.FromHours(1); // “at risk” if close to deadline
            s_dalConfig.InactivityRange = TimeSpan.FromDays(7);  // inactivity threshold
        }

        // =====================================================
        //  ADDRESSES POOL (near the company, with real lat/lon)
        //  We’ll pick from these for orders.
        // =====================================================
        private sealed record AddressPoint(string Address, double Lat, double Lon);

        private static IReadOnlyList<AddressPoint> CompanyAreaAddresses =>
            // A compact, hand-crafted list around greater Jerusalem / nearby cities (all < 70km).
            new List<AddressPoint>
            {
                new("King George St 20, Jerusalem, Israel",           31.7805, 35.2169),
                new("Ben Yehuda St 10, Jerusalem, Israel",            31.7800, 35.2200),
                new("Hillel St 12, Jerusalem, Israel",                 31.7808, 35.2190),
                new("Shmuel Hanagid St 2, Jerusalem, Israel",         31.7809, 35.2149),
                new("Agripas St 90, Jerusalem, Israel",               31.7827, 35.2132),
                new("Jaffa St 220, Jerusalem, Israel",                31.7905, 35.2067),
                new("Hanevi'im St 45, Jerusalem, Israel",             31.7832, 35.2230),
                new("Yafo 234, Jerusalem, Israel",                    31.7922, 35.2030),
                new("David Remez St 4, Jerusalem, Israel",            31.7714, 35.2274),
                new("Emek Refaim St 24, Jerusalem, Israel",           31.7658, 35.2218),
                new("Derech Hevron 120, Jerusalem, Israel",           31.7480, 35.2190),
                new("Aza St 34, Jerusalem, Israel",                   31.7806, 35.2134),
                new("Hebron Rd 28, Jerusalem, Israel",                31.7592, 35.2227),
                new("Yirmiyahu St 45, Jerusalem, Israel",             31.7941, 35.2098),
                new("Beit HaKerem 12, Jerusalem, Israel",             31.7726, 35.1888),
                new("Givat Shaul St 40, Jerusalem, Israel",           31.7880, 35.1770),
                new("Ramot Rd 10, Jerusalem, Israel",                 31.8190, 35.2030),
                new("Ma'ale Adumim Mall, Israel",                     31.7774, 35.2983),
                new("Mevaseret Zion, Hadar St 5, Israel",             31.8057, 35.1539),
                new("Giv'at Ze'ev, HaIvri St 3, Israel",              31.8579, 35.1690),
                new("Efrat, Dagan 7, Israel",                         31.6230, 35.1290),
                new("Beit Shemesh, Nahal Dolev 50, Israel",           31.7440, 34.9860),
                new("Modiin, Emek Zevulun 10, Israel",                31.9038, 35.0080),
                new("Ma'aleh Hamisha, Israel",                        31.8060, 35.1090),
                new("Shoresh, Israel",                                31.8068, 35.0469),
                new("Abu Ghosh, Israel",                              31.8060, 35.1090),
                new("Ramla, Herzl St 100, Israel",                    31.9316, 34.8655),
                new("Rehovot, Herzl St 150, Israel",                  31.8928, 34.8113),
                new("Tel Aviv, Ibn Gabirol 60, Israel",               32.0809, 34.7818),
                new("Rishon LeZion, Rothschild 120, Israel",          31.9697, 34.7896),
                new("Lod, HaAtzmaut 5, Israel",                       31.9513, 34.8881),
                new("Mevaseret Zion, Harel Mall, Israel",             31.8075, 35.1567),
                new("Har Adar, Israel",                               31.8254, 35.1396),
                new("Kiryat Yearim (Telz-Stone), Israel",             31.8063, 35.1319),
                new("Pisgat Ze'ev, Jerusalem, Israel",                31.8353, 35.2397),
                new("French Hill, Jerusalem, Israel",                 31.8047, 35.2339),
                new("Talpiot Industrial Zone, Jerusalem, Israel",     31.7489, 35.2212),
                new("Ramat Eshkol, Jerusalem, Israel",                31.8054, 35.2251),
                new("Atarot Industrial Park, Jerusalem, Israel",      31.8655, 35.2106)
            };

        // =================================
        //  COURIERS: create ≥ 20 couriers
        // =================================
        private static void createCouriers()
        {
            if (s_dalCourier == null || s_dalConfig == null)
                throw new InvalidOperationException("Courier/Config DAL not wired.");

            // You can freely edit these name pools:
            string[] firstNames = { "David", "Eli", "Yair", "Nir", "Avi", "Shai", "Noam", "Itai", "Omer", "Yossi",
                                    "Daniel", "Moshe", "Yaron", "Asaf", "Roee", "Haim", "Ariel", "Tal", "Oren", "Yoav",
                                    "Matan", "Elad", "Rami", "Ilan", "Gadi" };
            string[] lastNames = { "Cohen", "Levy", "Mizrahi", "Peretz", "Biton", "Avraham", "Yaakov", "Hadad",
                                    "Katz", "Mor", "Azulay", "Ben Ami", "Baron", "Shaked", "Ben Haim" };

            int targetCount = 20;
            int attempts = 0;

            // Cycle vehicle types to keep equal probabilities
            VehicleType[] typesCycle = { VehicleType.Car, VehicleType.Motorcycle, VehicleType.Bike, VehicleType.Truck };

            int created = 0;
            while (created < targetCount && attempts < targetCount * 10)
            {
                attempts++;

                int id;
                do { id = s_rand.Next(MIN_ID, MAX_ID); }
                while (s_dalCourier.Read(id) != null);

                string fullName = $"{Pick(firstNames)} {Pick(lastNames)}";
                string email = MakeEmail(fullName);
                string phone = MakePhone();

                // Start work sometime within the past 2 years (before Clock)
                DateTime startBase = new DateTime(s_dalConfig.Clock.Year - 2, 1, 1);
                int rangeDays = (s_dalConfig.Clock - startBase).Days;
                DateTime startWork = startBase.AddDays(s_rand.Next(Math.Max(1, rangeDays - 14))); // keep a small gap

                // Vehicle type (rotating for equal chance)
                var vType = typesCycle[created % typesCycle.Length];

                // Most couriers = active; a few inactive but with history
                bool isActive = s_rand.NextDouble() < 0.8;

                // MaxDistance: random for some, and logical by vehicle type
                double? maxDist = null;
                if (s_rand.NextDouble() < 0.7) // 70% have explicit max
                {
                    maxDist = vType switch
                    {
                        VehicleType.Bike => RandomInRange(4.0, 12.0),
                        VehicleType.Motorcycle => RandomInRange(15.0, 35.0),
                        VehicleType.Car => RandomInRange(30.0, s_dalConfig.MaxAirDistanceKm ?? 70.0),
                        VehicleType.Truck => RandomInRange(25.0, 60.0),
                        _ => 20.0
                    };
                }

                var courier = new Courier(
                    Id: id,
                    FullName: fullName,
                    PhoneNumber: phone,
                    Email: email,
                    CourierType: vType,
                    StartWorkTime: startWork,
                    MaxDistance: maxDist,
                    IsActive: isActive
                )
                {
                    Password = "1234" // placeholder for stage 1
                };

                s_dalCourier.Create(courier);
                created++;
            }
        }

        // =================================
        //  ORDERS: create ≥ 50 orders
        // =================================
        private static void createOrders()
        {
            if (s_dalOrder == null || s_dalConfig == null)
                throw new InvalidOperationException("Order/Config DAL not wired.");

            // Pools for random order properties
            var orderTypes = Enum.GetValues(typeof(OrderType)).Cast<OrderType>().ToArray();
            string[] customers = { "John Baker", "Emma Stone", "Olivia Smith", "Liam Brown", "Ava Davis",
                                   "Noah Miller", "Mia Wilson", "Ethan Moore", "Sophia Taylor", "Lucas Anderson",
                                   "Benjamin Thomas", "Charlotte Jackson", "Amelia White", "James Harris",
                                   "Michael Martin", "Henry Thompson", "Daniel Garcia", "David Martinez",
                                   "Matthew Robinson", "Samuel Clark", "Joseph Rodriguez", "Levi Lewis" };

            string[] descriptions =
            {
                "Basic cookware set", "Non-stick frying pan", "Stainless steel pot",
                "Cutlery for 6", "Glassware set", "Kitchen textiles bundle",
                "Hand blender", "Electric kettle", "Chef knife", "Pan with lid",
                "Set of mugs", "Wine glasses", "Serving spoons", "Cast-iron pan",
                "Food processor", "Coffee grinder", "Measuring cups"
            };

            var addresses = CompanyAreaAddresses.ToList();
            if (addresses.Count < 20)
                throw new InvalidOperationException("Need a larger addresses list.");

            int targetOrders = 50;
            DateTime now = s_dalConfig.Clock;

            // Orders spread over the last ~120 days
            DateTime start = now.AddDays(-120);

            int created = 0;
            int attempts = 0;

            while (created < targetOrders && attempts < targetOrders * 10)
            {
                attempts++;

                // Pick address
                var ap = Pick(addresses);

                // Sanity: keep within company’s MaxAirDistance (air distance)
                double distanceKm = HaversineKm(
                    s_dalConfig.Latitude!.Value, s_dalConfig.Longitude!.Value,
                    ap.Lat, ap.Lon);

                if (s_dalConfig.MaxAirDistanceKm is double maxAir &&
                    distanceKm > maxAir)
                {
                    // too far — try another
                    continue;
                }

                // Random order time in [start, now)
                int rangeDays = (now - start).Days;
                var orderTime = start.AddDays(s_rand.Next(Math.Max(1, rangeDays)));
                // Ensure not in the future (relative to Clock)
                if (orderTime >= now) orderTime = now.AddMinutes(-s_rand.Next(30, 240));

                var item = new Order(
                    Id: 0, // let DAL auto-assign if supported
                    OrderType: Pick(orderTypes),
                    Address: ap.Address,
                    Latitude: ap.Lat,
                    Longitude: ap.Lon,
                    CustomerName: Pick(customers),
                    CustomerPhone: MakePhone(),
                    IsBreakable: s_rand.NextDouble() < 0.3, // ~30% breakable
                    OrderTime: orderTime,
                    Description: Pick(descriptions)
                );

                // Prevent duplicates by (Address + time bucket + name) if needed:
                // Here we just rely on DAL duplicate checks if exist; otherwise it’s acceptable in stage 1.

                s_dalOrder.Create(item);
                created++;
            }
        }

        // =========================================
        //  DELIVERIES: depends on Couriers + Orders
        //  Targets:
        //   - ≥20 open orders (no closing delivery)
        //   - ≥10 “in progress” (delivery started, no end time)
        //   - ≥20 closed (with end time & outcome)
        // =========================================
        private static void createDeliveries()
        {
            if (s_dalDelivery == null || s_dalOrder == null || s_dalCourier == null || s_dalConfig == null)
                throw new InvalidOperationException("Delivery/Order/Courier/Config DAL not wired.");

            var orders = s_dalOrder.ReadAll().OrderBy(o => o.OrderTime).ToList();
            var couriers = s_dalCourier.ReadAll();
            if (orders.Count < 50 || couriers.Count < 20)
                throw new InvalidOperationException("Not enough orders/couriers to seed deliveries.");

            // Shuffle helpers
            orders = orders.OrderBy(_ => s_rand.Next()).ToList();
            couriers = couriers.OrderBy(_ => s_rand.Next()).ToList();

            // Partition goals
            int targetClosed = Math.Min(20, orders.Count / 2);
            int targetInProg = Math.Min(10, (orders.Count - targetClosed) / 2);
            // Remaining orders should stay open (no closing delivery)

            // Track courier schedules to avoid overlaps
            var courierBusy = new Dictionary<int, List<(DateTime start, DateTime end)>>();

            // Helper: register finished slot for a courier
            void RegisterSlot(int courierId, DateTime st, DateTime en)
            {
                if (!courierBusy.TryGetValue(courierId, out var lst))
                {
                    lst = new List<(DateTime, DateTime)>();
                    courierBusy[courierId] = lst;
                }
                lst.Add((st, en));
            }

            // Helper: check overlap for courier
            bool HasOverlap(int courierId, DateTime st, DateTime en)
            {
                if (!courierBusy.TryGetValue(courierId, out var lst)) return false;
                foreach (var (a, b) in lst)
                    if (!(en <= a || st >= b)) return true;
                return false;
            }

            // Make a local function to choose a courier that can accept this order (distance <= max)
            Courier? PickCourierForOrder(Order order, out double airKm, out VehicleType vtype)
            {
                airKm = HaversineKm(s_dalConfig.Latitude!.Value, s_dalConfig.Longitude!.Value, order.Latitude, order.Longitude);

                // Try random couriers until you find one with adequate MaxDistance (or without MaxDistance)
                foreach (var c in couriers.OrderBy(_ => s_rand.Next()))
                {
                    // If courier has MaxDistance, require airKm <= MaxDistance
                    if (c.MaxDistance.HasValue && airKm > c.MaxDistance.Value) continue;
                    vtype = c.CourierType;
                    return c;
                }
                vtype = VehicleType.Bike;
                return null;
            }

            int closedMade = 0, progMade = 0;
            foreach (var order in orders)
            {
                // Select whether this order becomes closed / in-progress / open
                bool makeClosed = closedMade < targetClosed && s_rand.NextDouble() < 0.6; // bias to meet target
                bool makeInProg = !makeClosed && progMade < targetInProg && s_rand.NextDouble() < 0.6;
                bool keepOpenOnly = (!makeClosed && !makeInProg);

                if (keepOpenOnly)
                {
                    // leave as open (no delivery that closes it).
                    continue;
                }

                // Pick courier for this order
                var courier = PickCourierForOrder(order, out var airKm, out var vtype);
                if (courier == null) continue; // cannot find suitable courier; leave open

                // Start time: after order time, but before Clock, and not overlapping for the courier
                DateTime minStart = order.OrderTime.AddMinutes(10);
                DateTime maxStart = s_dalConfig.Clock.AddMinutes(-30);
                if (minStart >= maxStart) minStart = order.OrderTime.AddMinutes(1);

                DateTime start;
                int guard = 0;
                while (true)
                {
                    guard++;
                    if (guard > 200) break;

                    start = RandomTime(minStart, maxStart);

                    // Estimate delivery duration by vehicle type and air distance (very rough)
                    double speed = vtype switch
                    {
                        VehicleType.Bike => s_dalConfig.BicycleAverageSpeedKmh,
                        VehicleType.Motorcycle => s_dalConfig.MotorcycleAverageSpeedKmh,
                        VehicleType.Car => s_dalConfig.CarAverageSpeedKmh,
                        VehicleType.Truck => s_dalConfig.TruckAverageSpeedKmh,
                        _ => 20.0
                    };

                    // One-way seconds ~ distance/speed, add handling/pickup overhead
                    var oneWayHours = (airKm / Math.Max(5.0, speed));
                    var duration = TimeSpan.FromMinutes((oneWayHours * 60.0) + s_rand.Next(10, 35));

                    DateTime end = start.Add(duration);
                    // If in-progress, we won't set end now; otherwise ensure no overlap
                    if (makeInProg)
                    {
                        if (!HasOverlap(courier.Id, start, start.Add(TimeSpan.FromMinutes(30))))
                        {
                            // Create an in-progress delivery (no end time)
                            var del = new Delivery(
                                Id: 0,
                                OrderId: order.Id,
                                CourierId: courier.Id,
                                shippingType: vtype,
                                StartDeliveryTime: start,
                                EndDeliveryTime: null,
                                DelvieryDistance: Math.Round(airKm, 2), // store the air distance for now
                                Status: OrderStatus.DeliveryFailed // temporary status until completion
                            );
                            s_dalDelivery.Create(del);
                            progMade++;
                            break;
                        }
                    }
                    else // makeClosed
                    {
                        if (!HasOverlap(courier.Id, start, end))
                        {
                            // Choose an ending status with healthy probabilities
                            var status = Pick(new[]
                            {
                                (OrderStatus.Delivered,         0.70),
                                (OrderStatus.Cancelled,         0.08),
                                (OrderStatus.CustomerUnfound,   0.08),
                                (OrderStatus.RefusedByCustomer, 0.07),
                                (OrderStatus.DeliveryFailed,    0.07),
                            });

                            var del = new Delivery(
                                Id: 0,
                                OrderId: order.Id,
                                CourierId: courier.Id,
                                shippingType: vtype,
                                StartDeliveryTime: start,
                                EndDeliveryTime: end,
                                DelvieryDistance: Math.Round(airKm, 2),
                                Status: status
                            );
                            s_dalDelivery.Create(del);
                            RegisterSlot(courier.Id, start, end);
                            closedMade++;
                            break;
                        }
                    }
                }
            }

            // (Optional) Reopen a few orders by creating a second delivery after a closed one
            var closedDeliveries = s_dalDelivery.ReadAll().Where(d => d.EndDeliveryTime != null).ToList();
            int reopenCount = Math.Min(3, closedDeliveries.Count / 10);
            int reopened = 0;

            foreach (var d in closedDeliveries.OrderBy(_ => s_rand.Next()))
            {
                if (reopened >= reopenCount) break;

                var order = s_dalOrder.Read(d.OrderId);
                var courier = s_dalCourier.Read(d.CourierId);
                if (order == null || courier == null) continue;

                // New attempt starts after previous end
                var newStart = d.EndDeliveryTime!.Value.AddMinutes(s_rand.Next(30, 180));
                if (newStart >= s_dalConfig.Clock) continue;

                var newEnd = newStart.AddMinutes(s_rand.Next(20, 90));
                if (HasOverlap(courier.Id, newStart, newEnd)) continue;

                var newStatus = Pick(new[]
                {
                    (OrderStatus.Delivered, 0.75),
                    (OrderStatus.DeliveryFailed, 0.25)
                });

                var del2 = new Delivery(
                    Id: 0,
                    OrderId: order.Id,
                    CourierId: courier.Id,
                    shippingType: courier.CourierType,
                    StartDeliveryTime: newStart,
                    EndDeliveryTime: newEnd,
                    DelvieryDistance: d.DelvieryDistance,
                    Status: newStatus
                );
                s_dalDelivery.Create(del2);
                RegisterSlot(courier.Id, newStart, newEnd);
                reopened++;
            }
        }

        // ==================
        //  Helper functions
        // ==================

        // Pick from array
        private static T Pick<T>(IReadOnlyList<T> arr) => arr[s_rand.Next(arr.Count)];

        // Weighted pick for enums
        private static OrderStatus Pick((OrderStatus, double)[] weighted)
        {
            double r = s_rand.NextDouble();
            double sum = 0;
            foreach (var (val, w) in weighted)
            {
                sum += w;
                if (r <= sum) return val;
            }
            return weighted.Last().Item1;
        }

        // Overload for VehicleType pick from array
        private static T Pick<T>(T[] arr) => arr[s_rand.Next(arr.Length)];

        private static string MakeEmail(string fullName)
        {
            string baseName = fullName.Replace(" ", ".").ToLowerInvariant();
            return $"{baseName}{s_rand.Next(10, 99)}@example.com";
        }

        private static string MakePhone()
        {
            // Very simple Israeli-like mobile pattern (e.g., 05X-XXXXXXX)
            int prefix = s_rand.Next(50, 59);
            int tail = s_rand.Next(1000000, 9999999);
            return $"0{prefix}-{tail}";
        }

        private static double RandomInRange(double min, double max)
        {
            if (max <= min) return min;
            return min + s_rand.NextDouble() * (max - min);
        }

        // Random time between [min, max)
        private static DateTime RandomTime(DateTime min, DateTime max)
        {
            if (max <= min) return min;
            var totalSec = (max - min).TotalSeconds;
            var add = s_rand.Next(0, Math.Max(1, (int)totalSec));
            return min.AddSeconds(add);
        }

        // Haversine (air) distance in kilometers
        private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371.0; // Earth radius in km
            double dLat = ToRad(lat2 - lat1);
            double dLon = ToRad(lon2 - lon1);
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return R * c;
        }

        private static double ToRad(double deg) => deg * Math.PI / 180.0;
    }
}