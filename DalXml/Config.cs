using System.Runtime.CompilerServices;

namespace Dal;
internal static class Config
{
    internal const string s_data_config_xml = "data-config.xml";
    internal const string s_couriers_xml = "couriers.xml";
    internal const string s_deliveries_xml = "deliverys.xml";
    internal const string s_orders_xml = "orders.xml";

    internal static int NextOrderId
    {
        get
        {
            try
            {
                return XMLTools.GetAndIncreaseConfigIntVal(s_data_config_xml, "NextOrderId");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting NextOrderId: {ex.Message}");
                Console.WriteLine($"Looking for file: {s_data_config_xml}");
                throw;
            }
        }
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        private set => XMLTools.SetConfigIntVal(s_data_config_xml, "NextOrderId", value);
    }

    internal static int NextDeliveryId
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetAndIncreaseConfigIntVal(s_data_config_xml, "NextDeliveryId");
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        private set => XMLTools.SetConfigIntVal(s_data_config_xml, "NextDeliveryId", value);
    }

    internal static DateTime Clock
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetConfigDateVal(s_data_config_xml, "Clock");
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        set => XMLTools.SetConfigDateVal(s_data_config_xml, "Clock", value);
    }
    internal static int ManagerId
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetConfigIntVal(s_data_config_xml, "ManagerId");
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        set => XMLTools.SetConfigIntVal(s_data_config_xml, "ManagerId", value);
    }
    internal static string ManagerPassword
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetConfigStringVal(s_data_config_xml, "ManagerPassword")!;
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        set => XMLTools.SetConfigStringVal(s_data_config_xml, "ManagerPassword", value);
    }
    internal static string? CompanyAddress
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetConfigStringVal(s_data_config_xml, "CompanyAddress");
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        set => XMLTools.SetConfigStringVal(s_data_config_xml, "CompanyAddress", value);
    }
    internal static double? Latitude
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetConfigDoubleVal(s_data_config_xml, "Latitude");
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        set => XMLTools.SetConfigDoubleVal(s_data_config_xml, "Latitude", value);
    }
    internal static double? Longitude
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetConfigDoubleVal(s_data_config_xml, "Longitude");
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        set => XMLTools.SetConfigDoubleVal(s_data_config_xml, "Longitude", value);
    }
    internal static double? MaxAirDistanceKm
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetConfigDoubleVal(s_data_config_xml, "MaxAirDistanceKm");
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        set => XMLTools.SetConfigDoubleVal(s_data_config_xml, "MaxAirDistanceKm", value);
    }
    internal static double CarAverageSpeedKmh
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetConfigDoubleVal(s_data_config_xml, "CarAverageSpeedKmh");
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        set => XMLTools.SetConfigDoubleVal(s_data_config_xml, "CarAverageSpeedKmh", value);
    }
    internal static double MotorcycleAverageSpeedKmh
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetConfigDoubleVal(s_data_config_xml, "MotorcycleAverageSpeedKmh");
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        set => XMLTools.SetConfigDoubleVal(s_data_config_xml, "MotorcycleAverageSpeedKmh", value);
    }
    internal static double BicycleAverageSpeedKmh
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetConfigDoubleVal(s_data_config_xml, "BicycleAverageSpeedKmh");
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        set => XMLTools.SetConfigDoubleVal(s_data_config_xml, "BicycleAverageSpeedKmh", value);
    }
    internal static double TruckAverageSpeedKmh
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetConfigDoubleVal(s_data_config_xml, "TruckAverageSpeedKmh");
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        set => XMLTools.SetConfigDoubleVal(s_data_config_xml, "TruckAverageSpeedKmh", value);
    }
    internal static TimeSpan MaxSupplyRange
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetConfigTimeSpanVal(s_data_config_xml, "MaxSupplyRange");
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        set => XMLTools.SetConfigTimeSpanVal(s_data_config_xml, "MaxSupplyRange", value);
    }
    internal static TimeSpan RiskRange
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetConfigTimeSpanVal(s_data_config_xml, "RiskRange");
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        set => XMLTools.SetConfigTimeSpanVal(s_data_config_xml, "RiskRange", value);
    }
    internal static TimeSpan InactivityRange
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetConfigTimeSpanVal(s_data_config_xml, "InactivityRange");
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        set => XMLTools.SetConfigTimeSpanVal(s_data_config_xml, "InactivityRange", value);
    }
    internal static string? RsaPrivateKeyPem
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetConfigStringVal(s_data_config_xml, "RsaPrivateKeyPem");
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        set => XMLTools.SetConfigStringVal(s_data_config_xml, "RsaPrivateKeyPem", value);
    }

    internal static string? RsaPublicKeyPem
    {
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        get => XMLTools.GetConfigStringVal(s_data_config_xml, "RsaPublicKeyPem");
        [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
        set => XMLTools.SetConfigStringVal(s_data_config_xml, "RsaPublicKeyPem", value);
    }

    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    internal static void Reset()
    {
        NextOrderId = 100;
        NextDeliveryId = 100;
        Clock = DateTime.Now;
        ManagerId = 12345;
        ManagerPassword = "manager1234";

        CompanyAddress = "jaffa, 100, jerusalem, israel";
        Latitude = 31.786167934785087;
        Longitude = 35.2126803;
        MaxAirDistanceKm = 170;

        CarAverageSpeedKmh = 50.0;
        MotorcycleAverageSpeedKmh = 60.0;
        BicycleAverageSpeedKmh = 15.0;
        TruckAverageSpeedKmh = 40.0;

        // Ranges
        MaxSupplyRange = TimeSpan.FromHours(4);
        RiskRange = TimeSpan.FromHours(1);
        InactivityRange = TimeSpan.FromDays(7);

        // RSA keys are generated lazily by BL when first needed.
        RsaPrivateKeyPem = string.Empty;
        RsaPublicKeyPem = string.Empty;
    }
}
