namespace DO
{
    /// <summary>
    /// Represents an order in the system with its associated details.
    /// </summary>
    /// <param name="Id">The unique identifier for the order.</param>
    /// <param name="OrderType">The type of the order.</param>
    /// <param name="Address">The delivery address for the order.</param>
    /// <param name="Latitude">The geographical latitude of the delivery location.</param>
    /// <param name="Longitude">The geographical longitude of the delivery location.</param>
    /// <param name="CustomerName">The name of the customer placing the order.</param>
    /// <param name="CustomerPhone">The contact phone number of the customer.</param>
    /// <param name="IsBreakable">Indicates whether the order contains breakable items.</param>
    /// <param name="OrderTime">The date and time when the order was placed.</param>
    /// <param name="Description">Optional description or additional notes for the order.</param>
    public record Order
    (
        int Id,
        OrderType OrderType,
        string Address,
        double Latitude,
        double Longitude,
        string CustomerName,
        string CustomerPhone,
        bool IsBreakable,
        DateTime OrderTime,
        string? Description = null
    )
    {
        /// <summary>
        /// Initializes a new instance of the Order record with default values.
        /// </summary>
        public Order() : this(0, OrderType.Pots, "", 0.0, 0.0, "", "", false, DateTime.Now, null) { }
    }
}
