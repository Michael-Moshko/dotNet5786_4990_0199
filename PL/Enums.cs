using System;
using System.Collections;
using System.Collections.Generic;

namespace PL;

internal class CouriersCollection : IEnumerable<BO.CourierFilterBy>
{
    static readonly IEnumerable<BO.CourierFilterBy> s_enums =
        (Enum.GetValues(typeof(BO.CourierFilterBy)) as IEnumerable<BO.CourierFilterBy>)!;

    public IEnumerator<BO.CourierFilterBy> GetEnumerator() => s_enums.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// Collection class for VehicleType enum values.
/// Used for binding to ComboBox in XAML.
/// </summary>
internal class VehicleTypeCollection : IEnumerable<BO.VehicleType>
{
    static readonly IEnumerable<BO.VehicleType> s_enums =
        (Enum.GetValues(typeof(BO.VehicleType)) as IEnumerable<BO.VehicleType>)!;

    public IEnumerator<BO.VehicleType> GetEnumerator() => s_enums.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// Collection class for OrderInListSortBy enum values.
/// Used for binding to ComboBox in XAML.
/// </summary>
internal class OrderInListSortByCollection : IEnumerable<BO.OrderInListSortBy>
{
    static readonly IEnumerable<BO.OrderInListSortBy> s_enums =
        (Enum.GetValues(typeof(BO.OrderInListSortBy)) as IEnumerable<BO.OrderInListSortBy>)!;

    public IEnumerator<BO.OrderInListSortBy> GetEnumerator() => s_enums.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// Collection class for OrderType enum values.
/// Used for binding to ComboBox in XAML.
/// </summary>
internal class OrderTypeCollection : IEnumerable<BO.OrderType>
{
    static readonly IEnumerable<BO.OrderType> s_enums =
        (Enum.GetValues(typeof(BO.OrderType)) as IEnumerable<BO.OrderType>)!;

    public IEnumerator<BO.OrderType> GetEnumerator() => s_enums.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// Collection class for valid courier delivery completion statuses.
/// Restricts the ComboBox to only show statuses that couriers can set when finishing a delivery.
/// Excludes non-terminal states (Open, InTreatment) and admin-only statuses (Cancelled).
/// </summary>
internal class CourierDeliveryStatusCollection : IEnumerable
{
    static readonly IEnumerable<BO.OrderStatus> s_enums = new List<BO.OrderStatus>()
    {
        BO.OrderStatus.Delivered,
        BO.OrderStatus.CustomerUnfound,
        BO.OrderStatus.RefusedByCustomer,
        BO.OrderStatus.DeliveryFailed
    };

    public IEnumerator GetEnumerator() => s_enums.GetEnumerator();
}

