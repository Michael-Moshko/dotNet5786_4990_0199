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
        DateTime OrderTime
    )
    {
        public double Latitude { get; set; } = 0.0;
        public double Longitude { get; set; } = 0.0;
        public string Address { get; set; } = "";
        public String? Description { get; set; } = null;
        public OrderType OrderType { get; set; } = OrderType.Pots;
        public string CustomerPhone { get; set; } = "";
        public string CustomerName { get; set; } = "";
        public bool IsBreakable { get; set; } = false;
        public double Weight { get; set; } = 0.0;

        public Order() : this(0, DateTime.Now) 
        {
            Description = null;
            Latitude = 0.0;
            Longitude = 0.0;
            Address = "";
            CustomerPhone = "";
            CustomerName = "";
            IsBreakable = false;
            Weight = 0.0;
        }
    }
}
