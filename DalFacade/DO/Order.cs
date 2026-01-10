namespace DO
{
    /// <summary>
    /// Represents an order in the system with its associated details.
    /// </summary>
    /// <param name="Id">The unique identifier for the order.</param>
    /// <param name="OrderTime">The date and time when the order was placed.</param>
    /// <param name="Latitude">The geographical latitude of the delivery location.</param>
    /// <param name="Longitude">The geographical longitude of the delivery location.</param>
    /// <param name="Address">The delivery address for the order.</param>
    /// <param name="Description">Optional description or additional notes for the order.</param>
    /// <param name="OrderType">The type of the order.</param>
    /// <param name="CustomerPhone">The contact phone number of the customer.</param>
    /// <param name="CustomerName">The name of the customer placing the order.</param>
    /// <param name="IsBreakable">Indicates whether the order contains breakable items.</param>
    /// <param name="Weight">The weight of the order.</param>
    /// <param name="WalkDistanceKm">Cached walking route distance (km) from company to delivery address; nullable if not computed.</param>
    /// <param name="DriveDistanceKm">Cached driving route distance (km) from company to delivery address; nullable if not computed.</param>
    public record Order
    (
        int Id,
        DateTime OrderTime,
        double Latitude,
        double Longitude,
        string Address,
        string? Description,
        OrderType OrderType,
        string CustomerPhone,
        string CustomerName,
        bool IsBreakable,
        double Weight,
        double? WalkDistanceKm,
        double? DriveDistanceKm
    )
    {
        public Order() : this(0, DateTime.Now, 0.0, 0.0, "", null, OrderType.Pots, "", "", false, 0.0, null, null)
        {}
    }
}
