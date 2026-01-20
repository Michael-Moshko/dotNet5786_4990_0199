namespace Dal;
using DalApi;
/// <summary>
/// Implementation of <see cref="IConfig"/> that delegates all configuration property access
/// to the static <see cref="Config"/> class.
/// </summary>
internal class ConfigImplementation : IConfig
{
    /// <summary>
    /// Gets or sets the current system clock time.
    /// </summary>
    public DateTime Clock
    {
        get => Config.Clock;
        set => Config.Clock = value;
    }

    /// <summary>
    /// Gets or sets the manager's unique identifier.
    /// </summary>
    public int ManagerId
    {
        get => Config.ManagerId;
        set => Config.ManagerId = value;
    }

    /// <summary>
    /// Gets or sets the manager's authentication password.
    /// </summary>
    public string? ManagerPassword
    {
        get => Config.ManagerPassword;
        set => Config.ManagerPassword = value !;
    }

    /// <summary>
    /// Gets or sets the company's physical address.
    /// </summary>
    public string? CompanyAddress
    {
        get => Config.CompanyAddress;
        set => Config.CompanyAddress = value;
    }

    /// <summary>
    /// Gets or sets the geographical latitude of the company location.
    /// </summary>
    public double? Latitude
    {
        get => Config.Latitude;
        set => Config.Latitude = value;
    }

    /// <summary>
    /// Gets or sets the geographical longitude of the company location.
    /// </summary>
    public double? Longitude
    {
        get => Config.Longitude;
        set => Config.Longitude = value;
    }

    /// <summary>
    /// Gets or sets the maximum allowed air distance in kilometers for deliveries.
    /// </summary>
    public double? MaxAirDistanceKm
    {
        get => Config.MaxAirDistanceKm;
        set => Config.MaxAirDistanceKm = value;
    }

    /// <summary>
    /// Gets or sets the average speed in kilometers per hour for car deliveries.
    /// </summary>
    public double CarAverageSpeedKmh
    {
        get => Config.CarAverageSpeedKmh;
        set => Config.CarAverageSpeedKmh = value;
    }

    /// <summary>
    /// Gets or sets the average speed in kilometers per hour for motorcycle deliveries.
    /// </summary>
    public double MotorcycleAverageSpeedKmh
    {
        get => Config.MotorcycleAverageSpeedKmh;
        set => Config.MotorcycleAverageSpeedKmh = value;
    }

    /// <summary>
    /// Gets or sets the average speed in kilometers per hour for bicycle deliveries.
    /// </summary>
    public double BicycleAverageSpeedKmh
    {
        get => Config.BicycleAverageSpeedKmh;
        set => Config.BicycleAverageSpeedKmh = value;
    }

    /// <summary>
    /// Gets or sets the average speed in kilometers per hour for truck deliveries.
    /// </summary>
    public double TruckAverageSpeedKmh
    {
        get => Config.TruckAverageSpeedKmh;
        set => Config.TruckAverageSpeedKmh = value;
    }

    /// <summary>
    /// Gets or sets the maximum time range allowed for order fulfillment.
    /// </summary>
    public TimeSpan MaxSupplyRange
    {
        get => Config.MaxSupplyRange;
        set => Config.MaxSupplyRange = value;
    }

    /// <summary>
    /// Gets or sets the time range that indicates a delivery is at risk.
    /// </summary>
    public TimeSpan RiskRange
    {
        get => Config.RiskRange;
        set => Config.RiskRange = value;
    }

    /// <summary>
    /// Gets or sets the maximum allowed duration of inactivity.
    /// </summary>
    public TimeSpan InactivityRange
    {
        get => Config.InactivityRange;
        set => Config.InactivityRange = value;
    }

    /// <summary>
    /// Gets or sets the RSA private key in PEM format (used by BL reversible encryption).
    /// </summary>
    public string? RsaPrivateKeyPem
    {
        get => Config.RsaPrivateKeyPem;
        set => Config.RsaPrivateKeyPem = value;             
    }

    /// <summary>
    /// Gets or sets the RSA public key in PEM format (used by BL reversible encryption).
    /// </summary>
    public string? RsaPublicKeyPem
    {
        get => Config.RsaPublicKeyPem;
        set => Config.RsaPublicKeyPem = value;
    }

    /// <summary>
    /// Resets all configuration settings to their default values by delegating to <see cref="Config.Reset"/>.
    /// </summary>
    public void Reset() => Config.Reset();
}
