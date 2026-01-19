namespace DalApi;
using DO;

/// <summary>
/// DAL configuration interface.
///
/// Acts as the DAL single source of truth for:
/// - application clock (may be simulated)
/// - manager credentials
/// - company location and operational parameters
/// - RSA key material persisted for BL reversible encryption
/// </summary>
public interface IConfig
{
    /// <summary>
    /// Gets or sets the current system clock time
    /// </summary>
    DateTime Clock { get; set; }

    /// <summary>
    /// Gets or sets the manager's unique identifier
    /// </summary>
    int ManagerId { get; set; }

    /// <summary>
    /// Gets or sets the manager's authentication password
    /// </summary>
    string ManagerPassword { get; set; }

    /// <summary>
    /// Gets or sets the company's physical address
    /// </summary>
    string? CompanyAddress { get; set; }

    /// <summary>
    /// Gets or sets the geographical latitude of the company location
    /// </summary>
    double? Latitude { get; set; }

    /// <summary>
    /// Gets or sets the geographical longitude of the company location
    /// </summary>
    double? Longitude { get; set; }

    /// <summary>
    /// Gets or sets the maximum allowed air distance in kilometers for deliveries
    /// </summary>
    double? MaxAirDistanceKm { get; set; }

    /// <summary>
    /// Gets or sets the average speed in kilometers per hour for car deliveries
    /// </summary>
    double CarAverageSpeedKmh { get; set; }

    /// <summary>
    /// Gets or sets the average speed in kilometers per hour for motorcycle deliveries
    /// </summary>
    double MotorcycleAverageSpeedKmh { get; set; }

    /// <summary>
    /// Gets or sets the average speed in kilometers per hour for bicycle deliveries
    /// </summary>
    double BicycleAverageSpeedKmh { get; set; }

    /// <summary>
    /// Gets or sets the average speed in kilometers per hour for truck deliveries
    /// </summary>
    double TruckAverageSpeedKmh { get; set; }

    /// <summary>
    /// Gets or sets the maximum time range allowed for order fulfillment
    /// </summary>
    TimeSpan MaxSupplyRange { get; set; }

    /// <summary>
    /// Gets or sets the time range that indicates a delivery is at risk
    /// </summary>
    TimeSpan RiskRange { get; set; }

    /// <summary>
    /// Gets or sets the maximum allowed duration of inactivity
    /// </summary>
    TimeSpan InactivityRange { get; set; }

    /// <summary>
    /// RSA private key in PEM format (used by BL reversible encryption).
    /// </summary>
    string? RsaPrivateKeyPem { get; set; }

    /// <summary>
    /// RSA public key in PEM format (used by BL reversible encryption).
    /// </summary>
    string? RsaPublicKeyPem { get; set; }

    /// <summary>
    /// Resets all configuration settings to their default values.
    /// </summary>
    void Reset();
}

