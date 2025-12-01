using DalApi;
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
    internal static TimeSpan GetDeliveryDuration(DO.Delivery delivery)
    {
        if (delivery.EndDeliveryTime.HasValue)
        {
            return delivery.EndDeliveryTime.Value - delivery.StartDeliveryTime;
        }
        return TimeSpan.Zero;
    }

    internal static double CalculateAirDistance(double targetLatitude, double targetLongitude, double? configLat, double? configLon)
    {
        var companyLatitude = configLat;
        var companyLongitude = configLon;

        if (!companyLatitude.HasValue || !companyLongitude.HasValue)
        {
            throw new InvalidOperationException("Company coordinates are not configured");
        }

        // Haversine formula for calculating distance between two coordinates
        const double earthRadiusKm = 6371.0;

        var dLat = DegreesToRadians(targetLatitude - companyLatitude.Value);
        var dLon = DegreesToRadians(targetLongitude - companyLongitude.Value);

        var lat1Rad = DegreesToRadians(companyLatitude.Value);
        var lat2Rad = DegreesToRadians(targetLatitude);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2) *
                Math.Cos(lat1Rad) * Math.Cos(lat2Rad);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return earthRadiusKm * c;
    }
    private static double DegreesToRadians(double degrees)
    {
        return degrees * Math.PI / 180.0;
    }

    internal static bool IsValidIsraeliId(int id)
    {
        string idStr = id.ToString();

        // Must be exactly 9 digits
        if (idStr.Length != 9 || !idStr.All(char.IsDigit))
        {
            return false;
        }

        // Israeli ID checksum algorithm
        int sum = 0;
        for (int i = 0; i < 9; i++)
        {
            int digit = int.Parse(idStr[i].ToString());
            int step = ((i % 2) + 1) * digit;
            sum += step > 9 ? step - 9 : step;
        }

        return sum % 10 == 0;
    }

    internal static bool IsValidIsraeliPhone(string phone)
    {
        // Remove any whitespace or dashes
        string cleanPhone = new string(phone.Where(char.IsDigit).ToArray());

        // Must start with 0 and have exactly 10 digits
        return cleanPhone.Length == 10 && cleanPhone.StartsWith("0");
    }

    internal static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        try
        {
            // Basic email validation using regex pattern
            var emailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
            return System.Text.RegularExpressions.Regex.IsMatch(email, emailPattern);
        }
        catch
        {
            return false;
        }
    }
    internal static async Task<(double Latitude, double Longitude)?> GetCoordinatesFromAddressAsync(string address, string apiKey = "692dc97aa2d9b253356967bkm6c6a92")
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return null;
        }

        try
        {
            using var httpClient = new HttpClient();
            string encodedAddress = Uri.EscapeDataString(address);
            string url = $"https://geocode.maps.co/search?q={encodedAddress}&api_key={apiKey}";

            var response = await httpClient.GetAsync(url);
            
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            string jsonResponse = await response.Content.ReadAsStringAsync();
            
            // Parse JSON response - expecting array of results
            using var document = System.Text.Json.JsonDocument.Parse(jsonResponse);
            var root = document.RootElement;

            if (root.GetArrayLength() == 0)
            {
                return null; // Address not found
            }

            // Get first result
            var firstResult = root[0];
            
            if (firstResult.TryGetProperty("lat", out var latElement) && 
                firstResult.TryGetProperty("lon", out var lonElement))
            {
                if (double.TryParse(latElement.GetString(), out double latitude) &&
                    double.TryParse(lonElement.GetString(), out double longitude))
                {
                    return (latitude, longitude);
                }
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

}
