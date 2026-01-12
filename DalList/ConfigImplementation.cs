namespace Dal;
using DalApi;
using System.Runtime.CompilerServices;

internal class ConfigImplementation : IConfig
{
    public DateTime Clock
    {
        get => Config.Clock;
        set => Config.Clock = value;
    }
    public int ManagerId
    {
        get => Config.ManagerId;
        set => Config.ManagerId = value;
    }

    public string? ManagerPassword
    {
        get => Config.ManagerPassword;
        set => Config.ManagerPassword = value;
    }

    public string? CompanyAddress
    {
        get => Config.CompanyAddress;
        set => Config.CompanyAddress = value;
    }

    public double? Latitude
    {
        get => Config.Latitude;
        set => Config.Latitude = value;
    }

    public double? Longitude
    {
        get => Config.Longitude;
        set => Config.Longitude = value;
    }

    public double? MaxAirDistanceKm
    {
        get => Config.MaxAirDistanceKm;
        set => Config.MaxAirDistanceKm = value;
    }

    public double CarAverageSpeedKmh
    {
        get => Config.CarAverageSpeedKmh;
        set => Config.CarAverageSpeedKmh = value;
    }

    public double MotorcycleAverageSpeedKmh
    {
        get => Config.MotorcycleAverageSpeedKmh;
        set => Config.MotorcycleAverageSpeedKmh = value;
    }

    public double BicycleAverageSpeedKmh
    {
        get => Config.BicycleAverageSpeedKmh;
        set => Config.BicycleAverageSpeedKmh = value;
    }

    public double TruckAverageSpeedKmh
    {
        get => Config.TruckAverageSpeedKmh;
        set => Config.TruckAverageSpeedKmh = value;
    }

    public TimeSpan MaxSupplyRange
    {
        get => Config.MaxSupplyRange;
        set => Config.MaxSupplyRange = value;
    }

    public TimeSpan RiskRange
    {
        get => Config.RiskRange;
        set => Config.RiskRange = value;
    }

    public TimeSpan InactivityRange
    {
        get => Config.InactivityRange;
        set => Config.InactivityRange = value;
    }

    public string? RsaPrivateKeyPem
    {        
        get => Config.RsaPrivateKeyPem;    
        set => Config.RsaPrivateKeyPem = value;
    }

    public string? RsaPublicKeyPem
    {
        get => Config.RsaPublicKeyPem;   
        set => Config.RsaPublicKeyPem = value;
    }
    public void Reset() => Config.Reset();
}
