namespace DO
{
    /// <summary>
    /// Order entity stored in DAL.
    ///
    /// Notes:
    /// - `Id` is typically assigned by the DAL implementation (use 0 when creating new orders).
    /// - `Latitude`/`Longitude` are persisted coordinates for the delivery address.
    /// - `WalkDistanceKm`/`DriveDistanceKm` are optional cached route distances (computed by BL on Add/Update)
    /// so later list/details computations can remain offline.
    /// </summary>
    /// <param name="Id">Unique identifier for the order. Use 0 for DAL auto-generation on create.</param>
    /// <param name="OrderTime">Timestamp when the order was placed.</param>
    /// <param name="Latitude">Latitude of the order delivery address.</param>
    /// <param name="Longitude">Longitude of the order delivery address.</param>
    /// <param name="Address">Delivery address (free text).</param>
    /// <param name="Description">Optional description/notes (documentation/instructions).</param>
    /// <param name="OrderType">Product category for the order.</param>
    /// <param name="CustomerPhone">Customer contact phone number.</param>
    /// <param name="CustomerName">Customer display name.</param>
    /// <param name="IsBreakable">Whether the order contains fragile items.</param>
    /// <param name="Weight">Order weight (kg).</param>
    /// <param name="WalkDistanceKm">Cached walking route distance (km); null if unknown.</param>
    /// <param name="DriveDistanceKm">Cached driving route distance (km); null if unknown.</param>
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
        /// <summary>
        /// Parameterless ctor for serializers.
        /// Initializes with placeholder values.
        /// </summary>
        public Order() : this(0, DateTime.Now, 0.0, 0.0, "", null, OrderType.Pots, "", "", false, 0.0, null, null)
        { }
    }
}
