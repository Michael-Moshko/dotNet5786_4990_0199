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

