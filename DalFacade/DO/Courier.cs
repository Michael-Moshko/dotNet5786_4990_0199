using System.Globalization;

namespace DO;

public record Courier
(
    int Id,
    string FullName,
    string PhoneNumber,
    string Email,
    VeicleType CourierType, 
    DateTime StartWorkTime,
    double? MaxDistance = null,
    bool IsActive = false
    )
{
    public String Password { get; set; }///check initial pass and enc
  ///  public Courier()
  ///  {
  ///  }
}
