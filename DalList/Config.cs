using System.Runtime.CompilerServices;

namespace Dal;
    /// <summary>
    /// Static configuration class that maintains system-wide settings and counters.
    /// </summary>
    internal static class Config
    {
        /// <summary>The initial order ID value.</summary>
        internal const int StartOrderId = 100;
        /// <summary>The initial delivery ID value.</summary>
        internal const int StartDeliveryId = 100;

    private static int s_nextOrderId = StartOrderId;
    private static int s_nextDeliveryId = StartDeliveryId;

    /// <summary>Gets and increments the next available order ID.</summary>
    internal static int NextOrderId { get => s_nextOrderId++; }
    /// <summary>Gets and increments the next available delivery ID.</summary>
    internal static int NextDeliveryId { get => s_nextDeliveryId++; }

    /// <summary>Current system clock time, can be modified for testing purposes.</summary>
    internal static DateTime Clock { get; set; } = DateTime.Now;

    /// <summary>The system manager's identifier.</summary>
    internal static int ManagerId;
    /// <summary>The system manager's password.</summary>
    internal static string ManagerPassword;

    /// <summary>The company's physical address.</summary>
    internal static string? CompanyAddress = null;

    /// <summary>The company's geographical latitude coordinate.</summary>
    internal static double? Latitude = null;
    /// <summary>The company's geographical longitude coordinate.</summary>
    internal static double? Longitude = null;

    /// <summary>Maximum air distance in kilometers for delivery operations.</summary>
    internal static double? MaxAirDistanceKm = null;

    /// <summary>Average speed in kilometers per hour for car deliveries.</summary>
    internal static double CarAverageSpeedKmh;
    /// <summary>Average speed in kilometers per hour for motorcycle deliveries.</summary>
    internal static double MotorcycleAverageSpeedKmh;
    /// <summary>Average speed in kilometers per hour for bicycle deliveries.</summary>
    internal static double BicycleAverageSpeedKmh;
    /// <summary>Average speed in kilometers per hour for truck deliveries.</summary>
    internal static double TruckAverageSpeedKmh;

    /// <summary>Maximum time range for supply operations.</summary>
    internal static TimeSpan MaxSupplyRange;
    /// <summary>Time range considered for risk assessment.</summary>
    internal static TimeSpan RiskRange;
    /// <summary>Time range threshold for inactivity detection.</summary>
    internal static TimeSpan InactivityRange;

    /// <summary>RSA private key in PEM format.</summary>
    internal static string? RsaPrivateKeyPem;

    /// <summary>RSA public key in PEM format.</summary>
    internal static string? RsaPublicKeyPem;

    /// <summary>
    /// Resets configuration to initial values, clearing location data and resetting IDs.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    internal static void Reset()
    {
        s_nextOrderId = StartOrderId;
        s_nextDeliveryId = StartDeliveryId;

        Clock = DateTime.Now;

        ManagerId = 12345;
        ManagerPassword = "manager123";

        CompanyAddress = "Jaffa 100, Jerusalem";
        Latitude = 31.786167934785087;
        Longitude = 35.2126803;
        MaxAirDistanceKm = 170;

        CarAverageSpeedKmh = 50.0;
        MotorcycleAverageSpeedKmh = 60.0;
        BicycleAverageSpeedKmh = 15.0;
        TruckAverageSpeedKmh = 40.0;

        // Ranges
        MaxSupplyRange = TimeSpan.FromDays(1);
        RiskRange = TimeSpan.FromHours(6);
        InactivityRange = TimeSpan.FromDays(4);

        // RSA keys are generated lazily by BL when first needed.
        RsaPrivateKeyPem = string.Empty;
        RsaPublicKeyPem = string.Empty;
        }
    }

