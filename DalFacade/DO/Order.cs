using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DO
{
    public record Order
    (
        int Id,
        OrderType 
        string Address,
        double Latitude,
        double Longitude,
        string CustomerName,
        string CustomerPhone,
        bool IsBreakable,
        DateTime OrderTime,
        string? Description = null
        )
}
