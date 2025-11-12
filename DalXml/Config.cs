using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Dal
{
    internal static class Config
    {
        internal const string s_data_config_xml = "data-config";
        internal const string s_couriers_xml = "couriers.xml";
        internal const string s_deliveries_xml = "deliveries.xml";
        internal const string s_orders_xml = "orders.xml";

        internal static int NextOrderId
        {
            get => XMLTools.GetAndIncreaseConfigIntVal(s_data_config_xml, "NextOrderId");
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
        internal static int ManagerPassword
        {
            get => XMLTools.GetConfigIntVal(s_data_config_xml, "ManagerPassword");
            set => XMLTools.SetConfigIntVal(s_data_config_xml, "ManagerPassword", value);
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


    }
