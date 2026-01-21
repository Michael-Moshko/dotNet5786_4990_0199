using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PL;

/// <summary>
/// WPF binding helper: provides a list of <see cref="BO.OrderStatus"/> values for ComboBox binding.
/// 
/// NOTE: this is NOT an enum (the enum lives in `BO`).
/// This class belongs to PL binding helpers (same category as `VehicleTypeCollection`, etc.).
/// </summary>
public sealed class OrderStatusCollection : IEnumerable
{
    private static readonly IReadOnlyList<BO.OrderStatus> s_statuses =
    Enum.GetValues(typeof(BO.OrderStatus)).Cast<BO.OrderStatus>().ToList();

    public IEnumerator GetEnumerator() => s_statuses.GetEnumerator();
}
