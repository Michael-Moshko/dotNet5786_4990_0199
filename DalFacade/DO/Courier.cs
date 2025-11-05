using System.Globalization;

namespace DO;

/// <summary>
/// Represents a courier in the delivery system.
/// This record encapsulates all essential information about a courier employee.
/// </summary>
/// <param name="Id">Unique identifier for the courier</param>
/// <param name="FullName">Full name of the courier</param>
/// <param name="PhoneNumber">Contact phone number of the courier</param>
/// <param name="Email">Email address of the courier</param>
/// <param name="CourierType">Type of vehicle used by the courier</param>
/// <param name="StartWorkTime">Date and time when the courier started working</param>
/// <param name="MaxDistance">Maximum delivery distance the courier can travel (nullable)</param>
/// <param name="IsActive">Indicates if the courier is currently active in the system</param>
public record Courier
(
    int Id,     
    DateTime StartWorkTime
)
{
    /// <summary>
    /// Gets or sets the password for courier authentication.
    /// Note: This should be properly encrypted in a production environment.
    /// </summary>
    public string Password { get; set; } = "";
    public string FullName { get; set; } = "";
    public string PhoneNumber { get; set; } = "";
    public string Email { get; set; } = "";
    public VehicleType CourierType { get; set; } = VehicleType.Bike;
    public double? MaxDistance { get; set; } = null;
    public bool IsActive { get; set; } = false;
    public Courier() : this(0, DateTime.Now)
    {
        Password = "";
        FullName = "";
        PhoneNumber = "";
        Email = "";
        CourierType = VehicleType.Bike;
        MaxDistance = null;
        IsActive = false;
    }
}