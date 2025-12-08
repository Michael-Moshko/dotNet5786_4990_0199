using DalApi;
using System.Collections;
using System.Linq;
using System.Linq;
using System.Linq;
using System.Linq;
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

            // Use reflection to list properties instead of calling ToString()
            var properties = typeof(T).GetProperties()
                .Select(p => $"{p.Name}: {p.GetValue(t)}");
            return string.Join(", ", properties);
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
    public static (double Latitude, double Longitude)? GetCoordinatesFromAddress(string address, string apiKey = "692dc97aa2d9b253356967bkm6c6a92")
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

            var response = httpClient.GetAsync(url).Result;
            
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            string jsonResponse = response.Content.ReadAsStringAsync().Result;
            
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
    internal static (double WalkDistance, double DriveDistance)? GetRouteDistances(double lat1, double lon1, double lat2, double lon2)
    {
        try
        {
            using var httpClient = new HttpClient();
            
            // Get driving distance
            string driveUrl = $"https://router.project-osrm.org/route/v1/driving/{lon1},{lat1};{lon2},{lat2}?overview=false";
            var driveResponse = httpClient.GetAsync(driveUrl).Result;
            
            if (!driveResponse.IsSuccessStatusCode)
            {
                return null;
            }
            
            string driveJsonResponse = driveResponse.Content.ReadAsStringAsync().Result;
            using var driveDocument = System.Text.Json.JsonDocument.Parse(driveJsonResponse);
            
            if (!driveDocument.RootElement.TryGetProperty("routes", out var driveRoutes) || 
                driveRoutes.GetArrayLength() == 0)
            {
                return null;
            }
            
            double driveDistance = driveRoutes[0].GetProperty("distance").GetDouble() / 1000.0; // Convert meters to km
            
            // Get walking distance
            string walkUrl = $"https://router.project-osrm.org/route/v1/foot/{lon1},{lat1};{lon2},{lat2}?overview=false";
            var walkResponse = httpClient.GetAsync(walkUrl).Result;
            
            if (!walkResponse.IsSuccessStatusCode)
            {
                return null;
            }
            
            string walkJsonResponse = walkResponse.Content.ReadAsStringAsync().Result;
            using var walkDocument = System.Text.Json.JsonDocument.Parse(walkJsonResponse);
            
            if (!walkDocument.RootElement.TryGetProperty("routes", out var walkRoutes) || 
                walkRoutes.GetArrayLength() == 0)
            {
                return null;
            }
            
            double walkDistance = walkRoutes[0].GetProperty("distance").GetDouble() / 1000.0; // Convert meters to km
            
            return (walkDistance, driveDistance);
        }
        catch
        {
            return null;
        }
    }
}
