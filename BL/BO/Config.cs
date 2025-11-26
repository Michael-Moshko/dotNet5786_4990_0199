namespace BO;

/// <summary>
/// Represents the system configuration settings for the delivery management system.
/// Contains manager credentials, company location, vehicle speed parameters, and operational time ranges.
/// </summary>
public class Config
{
    /// <summary>
    /// Gets or sets the manager's unique identifier.
    /// </summary>
    public int ManagerId { get; set; }

    /// <summary>
    /// Gets or sets the manager's password for authentication.
    /// </summary>
    public string ManagerPassword { get; set; }

    /// <summary>
    /// Gets or sets the company's physical address. Can be null if not specified.
    /// </summary>
    public string? CompanyAddress { get; set; }

    /// <summary>
    /// Gets or sets the maximum air distance in kilometers for deliveries. Can be null if not limited.
    /// </summary>
    public double? MaxAirDistanceKm { get; set; }

    /// <summary>
    /// Gets or sets the average speed of cars in kilometers per hour.
    /// </summary>
    public double CarAverageSpeedKmh { get; set; }

    /// <summary>
    /// Gets or sets the average speed of motorcycles in kilometers per hour.
    /// </summary>
    public double MotorcycleAverageSpeedKmh { get; set; }

    /// <summary>
    /// Gets or sets the average speed of bicycles in kilometers per hour.
    /// </summary>
    public double BicycleAverageSpeedKmh { get; set; }

    /// <summary>
    /// Gets or sets the average speed of trucks in kilometers per hour.
    /// </summary>
    public double TruckAverageSpeedKmh { get; set; }

    /// <summary>
    /// Gets or sets the maximum time range allowed for supply operations.
    /// </summary>
    public TimeSpan MaxSupplyRange { get; set; }

    /// <summary>
    /// Gets or sets the time range that indicates a risky delivery status.
    /// </summary>
    public TimeSpan RiskRange { get; set; }

    /// <summary>
    /// Gets or sets the time range after which a delivery is considered inactive.
    /// </summary>
    public TimeSpan InactivityRange { get; set; }
}
