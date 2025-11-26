using System.Collections;
namespace Helpers;
internal static class Tools
{
    public static string ToStringProperty<T>(this T t)
    {
        if (t == null) return string.Empty;
        
        // Handle collections (except strings)
        if (t is IEnumerable enumerable && t is not string)
        {
            return string.Join(", ", enumerable.Cast<object>());
        }
        
        return t.ToString() ?? string.Empty;
    }


}
