namespace DO;

/// <summary>
/// Defines the available vehicle types used in delivery operations.
/// Each type corresponds to a different delivery capacity and speed.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description><b>Bike</b> – For lightweight, short-distance deliveries</description></item>
/// <item><description><b>Motorcycle</b> – For medium-speed, urban deliveries</description></item>
/// <item><description><b>Car</b> – For standard-sized packages</description></item>
/// <item><description><b>Truck</b> – For heavy or bulk deliveries</description></item>
/// </list>
/// </remarks>
public enum VehicleType
{
    Bike,
    Motorcycle,
    Car,
    Truck
}

/// <summary>
/// Specifies all possible outcomes of an order’s delivery process.
/// Helps track whether a delivery was successful, cancelled, or failed.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description><b>Delivered</b> – Successfully completed delivery</description></item>
/// <item><description><b>Cancelled</b> – Order cancelled before completion</description></item>
/// <item><description><b>CustomerUnfound</b> – Recipient not found</description></item>
/// <item><description><b>RefusedByCustomer</b> – Customer refused the delivery</description></item>
/// <item><description><b>DeliveryFailed</b> – Other failure reason</description></item>
/// </list>
/// </remarks>
public enum OrderStatus
{
    Delivered,
    Cancelled,
    CustomerUnfound,
    RefusedByCustomer,
    DeliveryFailed
}

/// <summary>
/// Classifies product categories available for ordering.
/// Used to group and manage inventory according to product type.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description><b>Pots</b> – Cooking vessels for stovetop use</description></item>
/// <item><description><b>Pans</b> – Flat cooking vessels with handles</description></item>
/// <item><description><b>Cutlery</b> – Eating and serving utensils</description></item>
/// <item><description><b>Glassware</b> – Drinking and decorative glass items</description></item>
/// <item><description><b>Textiles</b> – Fabric-based household products</description></item>
/// <item><description><b>Electronics</b> – Electrical devices and appliances</description></item>
/// </list>
/// </remarks>
public enum OrderType
{
    Pots,
    Pans,
    Cutlery,
    Glassware,
    Textiles,
    Electronics
}
