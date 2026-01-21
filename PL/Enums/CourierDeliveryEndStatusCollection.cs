using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PL;

/// <summary>
/// WPF binding helper: provides the delivery end statuses that a courier is allowed to report.
/// Excludes <see cref="BO.DeliveryEndStatus.Cancelled"/> which is manager-only.
/// </summary>
public sealed class CourierDeliveryEndStatusCollection : IEnumerable
{
    private static readonly IReadOnlyList<BO.DeliveryEndStatus> s_statuses =
    Enum.GetValues(typeof(BO.DeliveryEndStatus))
    .Cast<BO.DeliveryEndStatus>()
    .Where(s => s != BO.DeliveryEndStatus.Cancelled)
    .ToList();

    public IEnumerator GetEnumerator() => s_statuses.GetEnumerator();
}
