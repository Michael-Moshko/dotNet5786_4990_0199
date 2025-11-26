using Helpers;

namespace BO;

/// <summary>
/// Represents a delivery courier and their operational details.
/// </summary>
/// <remarks>
/// Includes identity, contact info, vehicle type, availability, performance metrics,
/// and an optional currently assigned order.
/// </remarks>
public class Courier
{
    /// <summary>Gets the unique identifier of the courier.</summary>
    public int Id { get; init; }

    /// <summary>Gets or sets the full name of the courier.</summary>
    public string Name { get; set; }

    /// <summary>Gets or sets the contact phone number.</summary>
    public string Phone { get; set; }

    /// <summary>Gets or sets the contact email address.</summary>
    public string Email { get; set; }

    /// <summary>Gets or sets the authentication password (store securely).</summary>
    public string Password { get; set; }

    /// <summary>Gets or sets the vehicle type used for deliveries.</summary>
    public VehicleType VehicleType { get; set; }

    /// <summary>Gets the time the courier started working.</summary>
    public DateTime StartWorkTime { get; init; }

    /// <summary>Gets or sets the optional maximum delivery distance (in km).</summary>
    public double? MaxDistance { get; set; }

    /// <summary>Gets or sets whether the courier is currently active.</summary>
    public bool IsActive { get; set; }

    /// <summary>Gets or sets the total number of completed deliveries.</summary>
    public int AmountOfDeliveriesMade { get; set; }

    /// <summary>Gets or sets the number of deliveries completed late.</summary>
    public int AmountOfDeliveriesMadeLate { get; set; }

    /// <summary>Gets or sets the order the courier is currently delivering, if any.</summary>
    public BO.OrderInProgress? CourierOrderInProgress { get; set; }

    //public override string ToString() => this.ToStringProperty();//to 7c part
}
