using System.Globalization;
namespace DO;

/// <summary>
/// Represents a courier in the delivery system.
/// This record encapsulates all essential information about a courier employee.
/// </summary>
/// <param name="Id">Unique identifier for the courier.</param>
/// <param name="Password">Stored password value (typically RSA-encrypted Base64 produced by BL).</param>
/// <param name="FullName">Full name of the courier.</param>
/// <param name="PhoneNumber">Contact phone number of the courier.</param>
/// <param name="Email">Email address of the courier.</param>
/// <param name="CourierType">Type of vehicle used by the courier.</param>
/// <param name="StartWorkTime">Date and time when the courier started working.</param>
/// <param name="MaxDistance">Maximum delivery distance the courier can travel (nullable).</param>
/// <param name="IsActive">Indicates if the courier is currently active in the system.</param>
public record Courier
(
    int Id,
    string Password,
    string FullName,
    string PhoneNumber,
    string Email,
    VehicleType CourierType,
    DateTime StartWorkTime,
    double? MaxDistance,
    bool IsActive
)
{
    /// <summary>
    /// Parameterless ctor for serializers.
    /// Initializes with placeholder values.
    /// </summary>
    public Courier() : this(0, "", "", "", "", VehicleType.Bike, DateTime.Now, null, false)
    { }
}
