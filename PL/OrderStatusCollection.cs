using System.Collections;
using System.Collections.Generic;
using System;
using System.Linq;
using BO;

namespace PL;

/// <summary>
/// Collection class for OrderStatus enum values.
/// Used to populate ComboBox with delivery end status options.
/// </summary>
public class OrderStatusCollection : IEnumerable
{
    private readonly List<OrderStatus> _statuses;

    public OrderStatusCollection()
    {
        _statuses = Enum.GetValues(typeof(OrderStatus))
            .Cast<OrderStatus>()
            .Where(s => s != OrderStatus.Cancelled)
            .ToList();
    }

    public IEnumerator GetEnumerator() => _statuses.GetEnumerator();
}