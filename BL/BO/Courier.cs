using Helpers;
namespace BO;

public class Courier
{
    public int Id { get; init; }
    public string Name { get; set; }
    public string Phone { get; set; }
    public string Email { get; set; }
    public string Password { get; set; }
    public VehicleType VehicleType { get; set; }
    public DateTime StartWorkTime { get; init; }
    public double? MaxDistance { get; set; }
    public bool IsActive { get; set; }
    public int AmountOfDeliveriesMade { get; set; }
    public int AmountOfDeliveriesMadeLate { get; set; }
    public BO.OrderInProgress? CourierOrderInProgress { get; set; }

    //public override string ToString() => this.ToStringProperty();//to 7c part
}
