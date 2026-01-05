namespace Dal;
internal static class Config
{
    internal const string s_data_config_xml = "data-config.xml";
    internal const string s_couriers_xml = "couriers.xml";
    internal const string s_deliveries_xml = "deliveries.xml";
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
        private set => XMLTools.SetConfigIntVal(s_data_config_xml, "NextOrderId", value);
    }

    internal static int NextDeliveryId
    {
        get => XMLTools.GetAndIncreaseConfigIntVal(s_data_config_xml, "NextDeliveryId");
        private set => XMLTools.SetConfigIntVal(s_data_config_xml, "NextDeliveryId", value);
    }

    internal static DateTime Clock
    {
        get => XMLTools.GetConfigDateVal(s_data_config_xml, "Clock");
        set => XMLTools.SetConfigDateVal(s_data_config_xml, "Clock", value);
    }
    internal static int ManagerId
    {
        get => XMLTools.GetConfigIntVal(s_data_config_xml, "ManagerId");
        set => XMLTools.SetConfigIntVal(s_data_config_xml, "ManagerId", value);
    }
    internal static string ManagerPassword
    {
        get => XMLTools.GetConfigStringVal(s_data_config_xml, "ManagerPassword")!;
        set => XMLTools.SetConfigStringVal(s_data_config_xml, "ManagerPassword", value);
    }
    internal static string? CompanyAddress
    {
        get => XMLTools.GetConfigStringVal(s_data_config_xml, "CompanyAddress");
        set => XMLTools.SetConfigStringVal(s_data_config_xml, "CompanyAddress", value);
    }
    internal static double? Latitude
    {
        get => XMLTools.GetConfigDoubleVal(s_data_config_xml, "Latitude");
        set => XMLTools.SetConfigDoubleVal(s_data_config_xml, "Latitude", value);
    }
    internal static double? Longitude
    {
        get => XMLTools.GetConfigDoubleVal(s_data_config_xml, "Longitude");
        set => XMLTools.SetConfigDoubleVal(s_data_config_xml, "Longitude", value);
    }
    internal static double? MaxAirDistanceKm
    {
        get => XMLTools.GetConfigDoubleVal(s_data_config_xml, "MaxAirDistanceKm");
        set => XMLTools.SetConfigDoubleVal(s_data_config_xml, "MaxAirDistanceKm", value);
    }
    internal static double CarAverageSpeedKmh
    {
        get => XMLTools.GetConfigDoubleVal(s_data_config_xml, "CarAverageSpeedKmh");
        set => XMLTools.SetConfigDoubleVal(s_data_config_xml, "CarAverageSpeedKmh", value);
    }
    internal static double MotorcycleAverageSpeedKmh
    {
        get => XMLTools.GetConfigDoubleVal(s_data_config_xml, "MotorcycleAverageSpeedKmh");
        set => XMLTools.SetConfigDoubleVal(s_data_config_xml, "MotorcycleAverageSpeedKmh", value);
    }
    internal static double BicycleAverageSpeedKmh
    {
        get => XMLTools.GetConfigDoubleVal(s_data_config_xml, "BicycleAverageSpeedKmh");
        set => XMLTools.SetConfigDoubleVal(s_data_config_xml, "BicycleAverageSpeedKmh", value);
    }
    internal static double TruckAverageSpeedKmh
    {
        get => XMLTools.GetConfigDoubleVal(s_data_config_xml, "TruckAverageSpeedKmh");
        set => XMLTools.SetConfigDoubleVal(s_data_config_xml, "TruckAverageSpeedKmh", value);
    }
    internal static TimeSpan MaxSupplyRange
    {
        get => XMLTools.GetConfigTimeSpanVal(s_data_config_xml, "MaxSupplyRange");
        set => XMLTools.SetConfigTimeSpanVal(s_data_config_xml, "MaxSupplyRange", value);
    }
    internal static TimeSpan RiskRange
    {
        get => XMLTools.GetConfigTimeSpanVal(s_data_config_xml, "RiskRange");
        set => XMLTools.SetConfigTimeSpanVal(s_data_config_xml, "RiskRange", value);
    }
    internal static TimeSpan InactivityRange
    {
        get => XMLTools.GetConfigTimeSpanVal(s_data_config_xml, "InactivityRange");
        set => XMLTools.SetConfigTimeSpanVal(s_data_config_xml, "InactivityRange", value);
    }
    internal static string? RsaPrivateKeyPem
    {
        get => XMLTools.GetConfigStringVal(s_data_config_xml, "RsaPrivateKeyPem");
        set => XMLTools.SetConfigStringVal(s_data_config_xml, "RsaPrivateKeyPem", value);
    }

    internal static string? RsaPublicKeyPem
    {
        get => XMLTools.GetConfigStringVal(s_data_config_xml, "RsaPublicKeyPem");
        set => XMLTools.SetConfigStringVal(s_data_config_xml, "RsaPublicKeyPem", value);
    }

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
