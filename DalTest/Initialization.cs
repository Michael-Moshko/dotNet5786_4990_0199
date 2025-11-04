namespace DalTest;
using DalApi;
using DO;
using System.Runtime.InteropServices;


/// <summary>
/// Static class responsible for initializing test data in the DAL layer.
/// Provides functionality to create sample data for couriers, orders, deliveries, and system configuration.
/// </summary>
public static class Initialization
{
    private static IConfig? s_dalConfig;
    private static ICourier? s_dalCourier;
    private static IOrder? s_dalOrder;
    private static IDelivery? s_dalDelivery;

    private static readonly Random s_rand = new();

    
}
   