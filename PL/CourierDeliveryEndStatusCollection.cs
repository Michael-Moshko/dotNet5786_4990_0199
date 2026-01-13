using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BO;

namespace PL;

/// <summary>
/// Delivery end statuses that a courier is allowed to report.
/// Excludes <see cref="DeliveryEndStatus.Cancelled"/> which is manager-only.
/// </summary>
public sealed class CourierDeliveryEndStatusCollection : IEnumerable
{
 private static readonly IReadOnlyList<DeliveryEndStatus> s_statuses =
 Enum.GetValues(typeof(DeliveryEndStatus))
 .Cast<DeliveryEndStatus>()
 .Where(s => s != DeliveryEndStatus.Cancelled)
 .ToList();

 public IEnumerator GetEnumerator() => s_statuses.GetEnumerator();
}
