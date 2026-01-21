using System.Runtime.CompilerServices;

namespace Dal;

/// <summary>
/// DAL-level configuration storage.
/// Holds system-wide settings (clock, manager creds, company location, etc.)
/// and DAL ID counters for auto-increment IDs.
///
/// Notes:
/// - This is intentionally internal to DAL implementations.
/// - `Clock` is the authoritative application time and may be advanced by the simulator.
/// - RSA keys are persisted here so BL can encrypt/decrypt passwords consistently.
/// </summary>
internal static class Config
{
    /// <summary>The initial order ID value used for DAL auto-increment.</summary>
    internal const int StartOrderId = 100;
    /// <summary>The initial delivery ID value used for DAL auto-increment.</summary>
    internal const int StartDeliveryId = 100;

    // Backing counters for Next*Id properties.
    private static int s_nextOrderId = StartOrderId;
    private static int s_nextDeliveryId = StartDeliveryId;

    /// <summary>
    /// Gets and increments the next available order ID.
    /// NOTE: This is not thread-safe unless caller synchronizes access (BL uses `BlMutex`).
    /// </summary>
    internal static int NextOrderId { get => s_nextOrderId++; }

    /// <summary>
    /// Gets and increments the next available delivery ID.
    /// NOTE: This is not thread-safe unless caller synchronizes access (BL uses `BlMutex`).
    /// </summary>
    internal static int NextDeliveryId { get => s_nextDeliveryId++; }

    /// <summary>
    /// Current system clock time.
    /// BL reads/writes this value to support simulation and time-based policies.
    /// </summary>
    internal static DateTime Clock { get; set; } = DateTime.Now;

    /// <summary>The system manager's identifier.</summary>
    internal static int ManagerId;
    /// <summary>
    /// The system manager's password.
    /// May be stored as plain text (legacy) or RSA-encrypted Base64 (new).
    /// </summary>
    internal static string ManagerPassword = string.Empty;

    /// <summary>The company's physical address (used for geocoding and UI map display).</summary>
    internal static string? CompanyAddress = null;

    /// <summary>Company latitude (cached to avoid geocoding on every list/read call).</summary>
    internal static double? Latitude = null;
    /// <summary>Company longitude (cached to avoid geocoding on every list/read call).</summary>
    internal static double? Longitude = null;

    /// <summary>Maximum air distance (km) allowed for deliveries (used to validate courier max distance).</summary>
    internal static double? MaxAirDistanceKm = null;

    /// <summary>Average speed (km/h) used for time estimation for car deliveries.</summary>
    internal static double CarAverageSpeedKmh;
    /// <summary>Average speed (km/h) used for time estimation for motorcycle deliveries.</summary>
    internal static double MotorcycleAverageSpeedKmh;
    /// <summary>Average speed (km/h) used for time estimation for bike deliveries.</summary>
    internal static double BicycleAverageSpeedKmh;
    /// <summary>Average speed (km/h) used for time estimation for truck deliveries.</summary>
    internal static double TruckAverageSpeedKmh;

    /// <summary>Maximum time allowed from order creation / delivery start before being considered late.</summary>
    internal static TimeSpan MaxSupplyRange;
    /// <summary>Time window near deadline where delivery is considered "InRisk".</summary>
    internal static TimeSpan RiskRange;
    /// <summary>Time without activity after which a courier may be auto-deactivated.</summary>
    internal static TimeSpan InactivityRange;

    /// <summary>
    /// RSA private key in PEM format.
    /// Stored in DAL config so BL can persist it across application runs.
    /// </summary>
    internal static string? RsaPrivateKeyPem;
    /// <summary>
    /// RSA public key in PEM format.
    /// Stored in DAL config so BL can persist it across application runs.
    /// </summary>
    internal static string? RsaPublicKeyPem;

    /// <summary>
    /// Resets configuration to default values.
    /// This is used by DAL reset/init flows.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage7
    internal static void Reset()
    {
        // Reset auto-increment counters.
        s_nextOrderId = StartOrderId;
        s_nextDeliveryId = StartDeliveryId;

        // Reset clock to real time; simulator may override later.
        Clock = DateTime.Now;

        // Default manager credentials used by tests.
        ManagerId = 12345;
        ManagerPassword = "manager1234";

        // Default company location.
        CompanyAddress = "Jaffa100, Jerusalem";
        Latitude = 31.786167934785087;
        Longitude = 35.2126803;
        MaxAirDistanceKm = 170;

        // Default average speeds.
        CarAverageSpeedKmh = 50.0;
        MotorcycleAverageSpeedKmh = 60.0;
        BicycleAverageSpeedKmh = 15.0;
        TruckAverageSpeedKmh = 40.0;

        // Default ranges.
        MaxSupplyRange = TimeSpan.FromDays(1);
        RiskRange = TimeSpan.FromHours(6);
        InactivityRange = TimeSpan.FromDays(4);

        // RSA keys are generated lazily by BL when first needed.
        // Empty string indicates "not generated yet".
        RsaPrivateKeyPem = string.Empty;
        RsaPublicKeyPem = string.Empty;
    }
}

