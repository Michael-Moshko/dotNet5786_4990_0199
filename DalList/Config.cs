namespace Dal
{
    internal static class Config
    {
        internal const int StartOrderId = 1;
        internal const int StartDeliveryId = 1;

        private static int s_nextOrderId = StartOrderId;       // private static: s_camelCase
        private static int s_nextDeliveryId = StartDeliveryId; // private static: s_camelCase

        internal static int NextOrderId { get => s_nextOrderId++; }
        internal static int NextDeliveryId { get => s_nextDeliveryId++; }

        internal static DateTime Clock { get; set; } = DateTime.Now;

        internal static int ManagerId;
        internal static string ManagerPassword;

        internal static string? CompanyAddress = null;

        internal static double? Latitude = null;
        internal static double? Longitude = null;

        internal static double? MaxAirDistanceKm = null;

        internal static double CarAverageSpeedKmh;
        internal static double MotorcycleAverageSpeedKmh;
        internal static double BicycleAverageSpeedKmh;
        internal static double TruckAverageSpeedKmh;

        internal static TimeSpan MaxSupplyRange;
        internal static TimeSpan RiskRange;
        internal static TimeSpan InactivityRange;

        internal static void Reset()
        {
            s_nextOrderId = StartOrderId;
            s_nextDeliveryId = StartDeliveryId;
            Clock = DateTime.Now;

            CompanyAddress = null;
            Latitude = null;
            Longitude = null;
            MaxAirDistanceKm = null;

        }
    }
}
