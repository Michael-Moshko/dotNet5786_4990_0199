namespace DO;
public record class Delivery
(
    int Id,
    int OrderId, 
    int CourierId, 
    VehicleType shippingType, 
    DateTime StartDeliveryTime,
    DateTime? EndDeliveryTime,
    double? MaxDistance,


)
