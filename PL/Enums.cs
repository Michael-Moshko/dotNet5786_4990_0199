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

