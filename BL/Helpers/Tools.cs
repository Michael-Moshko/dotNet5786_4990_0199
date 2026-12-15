using System.Collections;
using System.Collections.Concurrent;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DalApi;

namespace Helpers;

public static partial class Tools
{
    /// <summary>
    /// Reflection-based dump of public properties.
    /// Used as a safe default for BO ToString() implementations.
    /// </summary>
    public static string ToStringProperty<T>(this T t)
    {
        if (t == null) return string.Empty;

        // Handle collections (except strings) by joining items.
        if (t is IEnumerable enumerable && t is not string)
        {
            return string.Join(", ", enumerable.Cast<object>());
        }

        // Use reflection to list properties instead of calling ToString().
        // This avoids having to implement ToString() on every BO type.
        var properties = typeof(T).GetProperties()
         .Select(p => $"{p.Name}: {p.GetValue(t)}");
        return string.Join(", ", properties);
    }

    /// <summary>
    /// Calculates duration for closed deliveries.
    /// For open deliveries (no end time) returns TimeSpan.Zero.
    /// </summary>
    internal static TimeSpan GetDeliveryDuration(DO.Delivery delivery)
    {
        if (delivery.EndDeliveryTime.HasValue)
        {
            return delivery.EndDeliveryTime.Value - delivery.StartDeliveryTime;
        }
        return TimeSpan.Zero;
    }

    /// <summary>
    /// Calculates air distance (great-circle) between company and destination.
    /// Uses Haversine formula.
    /// </summary>
    internal static double CalculateAirDistance(double targetLatitude, double targetLongitude, double? configLat, double? configLon)
    {
        var companyLatitude = configLat;
        var companyLongitude = configLon;

        if (!companyLatitude.HasValue || !companyLongitude.HasValue)
        {
            throw new InvalidOperationException("Company coordinates are not configured");
        }

        // Earth radius in km.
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

    /// <summary>
    /// Israeli ID validation (checksum algorithm, 9 digits).
    /// </summary>
    internal static bool IsValidIsraeliId(int id)
    {
        string idStr = id.ToString();

        // Must be exactly 9 digits.
        if (idStr.Length != 9 || !idStr.All(char.IsDigit))
        {
            return false;
        }

        // Israeli ID checksum.
        int sum = 0;
        for (int i = 0; i < 9; i++)
        {
            int digit = int.Parse(idStr[i].ToString());
            int step = ((i % 2) + 1) * digit;
            sum += step > 9 ? step - 9 : step;
        }

        return sum % 10 == 0;
    }

    /// <summary>
    /// Very simple Israeli phone validation:
    /// removes separators and validates 10 digits starting with 0.
    /// </summary>
    internal static bool IsValidIsraeliPhone(string phone)
    {
        string cleanPhone = new string(phone.Where(char.IsDigit).ToArray());
        return cleanPhone.Length == 10 && cleanPhone.StartsWith("0");
    }

    /// <summary>
    /// Basic email validation using regex.
    /// </summary>
    internal static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        try
        {
            var emailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
            return System.Text.RegularExpressions.Regex.IsMatch(email, emailPattern);
        }
        catch
        {
            return false;
        }
    }

    // ----------------- Network calls (Stage7 async) -----------------

    // Shared HttpClient instance for all network calls.
    private static readonly HttpClient s_http = new();

    // Cache key for route distance calls to OSRM.
    private readonly record struct DistanceCacheKey(
        string Mode,
        double SrcLat,
        double SrcLon,
        double DestLat,
        double DestLon);

    // Cache for OSRM route-distance calls (km). Task<double?> so concurrent callers share one request.
    private static readonly ConcurrentDictionary<DistanceCacheKey, Task<double?>> s_routeDistanceCache = new();

    private const string GeocodingApiKey = "צריך פה להכניס מפתח";

    /// <summary>
    /// Geocodes an address into coordinates using maps.co.
    /// Returns null when no API key is configured or geocoding fails.
    /// </summary>
    public static async Task<(double Latitude, double Longitude)?> GetCoordinatesFromAddressAsync(
    string address,
    string apiKey = GeocodingApiKey)
    {
        if (string.IsNullOrWhiteSpace(address) || string.IsNullOrWhiteSpace(apiKey) ||
            apiKey == "צריך פה להכניס מפתח")
            return null;

        string encodedAddress = Uri.EscapeDataString(address);
        string url = $"https://geocode.maps.co/search?q={encodedAddress}&api_key={apiKey}";

        try
        {
            using var response = await s_http.GetAsync(url).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                return null;

            var jsonResponse = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            using var document = JsonDocument.Parse(jsonResponse);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() == 0)
                return null;

            var firstResult = root[0];
            if (firstResult.TryGetProperty("lat", out var latElement) &&
                firstResult.TryGetProperty("lon", out var lonElement) &&
                double.TryParse(latElement.GetString(), out double latitude) &&
                double.TryParse(lonElement.GetString(), out double longitude))
            {
                return (latitude, longitude);
            }

            return null;
        }
        catch
        {
            // Treat network/parsing errors as "no result".
            return null;
        }
    }

    /// <summary>
    /// Returns walking and driving distances (km) using OSRM public server.
    /// Returns null if either distance cannot be fetched.
    /// </summary>
    public static async Task<(double WalkDistance, double DriveDistance)?> GetRouteDistancesAsync(
    double lat1,
    double lon1,
    double lat2,
    double lon2)
    {
        // OSRM expects lon,lat order.
        var driveTask = GetRouteDistanceKmAsync("driving", lat1, lon1, lat2, lon2);
        // Foot profile is typically "foot" in OSRM public instance.
        var walkTask = GetRouteDistanceKmAsync("foot", lat1, lon1, lat2, lon2);

        await Task.WhenAll(driveTask, walkTask).ConfigureAwait(false);

        var driveKm = await driveTask.ConfigureAwait(false);
        var walkKm = await walkTask.ConfigureAwait(false);

        if (driveKm is null || walkKm is null)
            return null;

        return (walkKm.Value, driveKm.Value);
    }

    private static Task<double?> GetRouteDistanceKmAsync(string mode, double lat1, double lon1, double lat2, double lon2)
    {
        // Canonicalize key (avoid cache misses due to rounding noise).
        static double R(double v) => Math.Round(v, 6);
        var key = new DistanceCacheKey(mode, R(lat1), R(lon1), R(lat2), R(lon2));
        return s_routeDistanceCache.GetOrAdd(key, _ => FetchRouteDistanceKmAsync(mode, lat1, lon1, lat2, lon2));
    }

    private static async Task<double?> FetchRouteDistanceKmAsync(string mode, double lat1, double lon1, double lat2, double lon2)
    {
        try
        {
            string url = $"https://router.project-osrm.org/route/v1/{mode}/{lon1},{lat1};{lon2},{lat2}?overview=false";
            using var response = await s_http.GetAsync(url).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                return null;

            string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            using var doc = JsonDocument.Parse(json);

            if (!doc.RootElement.TryGetProperty("routes", out var routes) ||
        routes.ValueKind != JsonValueKind.Array ||
             routes.GetArrayLength() == 0)
                return null;

            double distanceMeters = routes[0].GetProperty("distance").GetDouble();
            return distanceMeters / 1000.0;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Returns GeoJSON geometry for a walking route (for map rendering).
    /// </summary>
    public static async Task<string?> GetWalkingRouteGeometryAsync(double lat1, double lon1, double lat2, double lon2)
    {
        try
        {
            string url = $"https://router.project-osrm.org/route/v1/foot/{lon1},{lat1};{lon2},{lat2}?overview=full&geometries=geojson";
            using var response = await s_http.GetAsync(url).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                return null;

            string jsonResponse = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            using var document = JsonDocument.Parse(jsonResponse);

            if (!document.RootElement.TryGetProperty("routes", out var routes) || routes.GetArrayLength() == 0)
                return null;

            var firstRoute = routes[0];
            return firstRoute.TryGetProperty("geometry", out var geometry) ? geometry.GetRawText() : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Returns GeoJSON geometry for a driving route (for map rendering).
    /// </summary>
    public static async Task<string?> GetDrivingRouteGeometryAsync(double lat1, double lon1, double lat2, double lon2)
    {
        try
        {
            string url = $"https://router.project-osrm.org/route/v1/driving/{lon1},{lat1};{lon2},{lat2}?overview=full&geometries=geojson";
            using var response = await s_http.GetAsync(url).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                return null;

            string jsonResponse = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            using var document = JsonDocument.Parse(jsonResponse);

            if (!document.RootElement.TryGetProperty("routes", out var routes) || routes.GetArrayLength() == 0)
                return null;

            var firstRoute = routes[0];
            return firstRoute.TryGetProperty("geometry", out var geometry) ? geometry.GetRawText() : null;
        }
        catch
        {
            return null;
        }
    }

    // ----------------- Legacy sync wrappers (avoid using in UI threads) -----------------

    // Sync wrappers exist only for compatibility.
    // They block the calling thread; do NOT call them from UI threads.

    [Obsolete("Use GetCoordinatesFromAddressAsync instead")]
    public static (double Latitude, double Longitude)? GetCoordinatesFromAddress(string address, string apiKey = GeocodingApiKey)
        => GetCoordinatesFromAddressAsync(address, apiKey).GetAwaiter().GetResult();

    [Obsolete("Use GetRouteDistancesAsync instead")]
    public static (double WalkDistance, double DriveDistance)? GetRouteDistances(double lat1, double lon1, double lat2, double lon2)
    => GetRouteDistancesAsync(lat1, lon1, lat2, lon2).GetAwaiter().GetResult();

    [Obsolete("Use GetWalkingRouteGeometryAsync instead")]
    public static string? GetWalkingRouteGeometry(double lat1, double lon1, double lat2, double lon2)
          => GetWalkingRouteGeometryAsync(lat1, lon1, lat2, lon2).GetAwaiter().GetResult();

    [Obsolete("Use GetDrivingRouteGeometryAsync instead")]
    public static string? GetDrivingRouteGeometry(double lat1, double lon1, double lat2, double lon2)
        => GetDrivingRouteGeometryAsync(lat1, lon1, lat2, lon2).GetAwaiter().GetResult();

    /// <summary>
    /// Generates HTML for an interactive Leaflet map showing company and delivery locations.
    /// The HTML is intended to be loaded into WebView2 (PL).
    /// </summary>
    public static string GenerateMapHtml(
        double companyLat, double companyLon, string companyAddress,
        double orderLat, double orderLon, string orderAddress,
        string? routeGeometry = null, string routeType = "")
    {
        var html = new StringBuilder();
        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html>");
        html.AppendLine("<head>");
        html.AppendLine("<meta charset='utf-8' />");
        html.AppendLine("<meta name='viewport' content='width=device-width, initial-scale=1.0'>");
        html.AppendLine("<title>Order Delivery Map</title>");
        html.AppendLine("<link rel='stylesheet' href='https://unpkg.com/leaflet@1.9.4/dist/leaflet.css' />");
        html.AppendLine("<script src='https://unpkg.com/leaflet@1.9.4/dist/leaflet.js'></script>");
        html.AppendLine("<style>");
        html.AppendLine("body { margin:0; padding:0; }");
        html.AppendLine("#map { height:100vh; width:100%; }");
        html.AppendLine(".custom-popup { font-family: 'Segoe UI', Tahoma, sans-serif; }");
        html.AppendLine(".custom-popup h3 { margin:0 0 10px 0; color: #00809D; }");
        html.AppendLine(".custom-popup p { margin:5px 0; }");
        html.AppendLine("</style>");
        html.AppendLine("</head>");
        html.AppendLine("<body>");
        html.AppendLine("<div id='map'></div>");
        html.AppendLine("<script>");
        html.AppendLine($"var companyLat = {companyLat.ToString(System.Globalization.CultureInfo.InvariantCulture)};");
        html.AppendLine($"var companyLon = {companyLon.ToString(System.Globalization.CultureInfo.InvariantCulture)};");
        html.AppendLine($"var orderLat = {orderLat.ToString(System.Globalization.CultureInfo.InvariantCulture)};");
        html.AppendLine($"var orderLon = {orderLon.ToString(System.Globalization.CultureInfo.InvariantCulture)};");

        html.AppendLine("var map = L.map('map').setView([companyLat, companyLon], 13);");
        html.AppendLine("L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {");
        html.AppendLine("    attribution: '© OpenStreetMap contributors'");
        html.AppendLine("}).addTo(map);");

        // Company marker
        html.AppendLine("var companyIcon = L.icon({");
        html.AppendLine("    iconUrl: 'https://raw.githubusercontent.com/pointhi/leaflet-color-markers/master/img/marker-icon-2x-blue.png',");
        html.AppendLine("  shadowUrl: 'https://cdnjs.cloudflare.com/ajax/libs/leaflet/1.9.4/images/marker-shadow.png',");
        html.AppendLine("    iconSize: [25, 41], iconAnchor: [12, 41], popupAnchor: [1, -34], shadowSize: [41, 41]");
        html.AppendLine("});");
        html.AppendLine($"var companyMarker = L.marker([companyLat, companyLon], {{icon: companyIcon}}).addTo(map);");
        html.AppendLine($"companyMarker.bindPopup(\"<div class='custom-popup'><h3>🏢 Company Location</h3><p>{EscapeHtml(companyAddress)}</p></div>\");");

        // Order marker
        html.AppendLine("var orderIcon = L.icon({");
        html.AppendLine("    iconUrl: 'https://raw.githubusercontent.com/pointhi/leaflet-color-markers/master/img/marker-icon-2x-red.png',");
        html.AppendLine("    shadowUrl: 'https://cdnjs.cloudflare.com/ajax/libs/leaflet/1.9.4/images/marker-shadow.png',");
        html.AppendLine("  iconSize: [25, 41], iconAnchor: [12, 41], popupAnchor: [1, -34], shadowSize: [41, 41]");
        html.AppendLine("});");
        html.AppendLine($"var orderMarker = L.marker([orderLat, orderLon], {{icon: orderIcon}}).addTo(map);");
        html.AppendLine($"orderMarker.bindPopup(\"<div class='custom-popup'><h3>📦 Delivery Address</h3><p>{EscapeHtml(orderAddress)}</p></div>\");");

        // Route if provided
        if (!string.IsNullOrEmpty(routeGeometry))
        {
            string color = routeType.ToLower() == "walking" ? "#FF7601" : "#00809D";
            html.AppendLine($"var routeGeoJSON = {routeGeometry};");
            html.AppendLine("L.geoJSON(routeGeoJSON, {");
            html.AppendLine($"    style: {{ color: '{color}', weight: 5, opacity: 0.7 }}");
            html.AppendLine("}).addTo(map);");
        }

        // Fit bounds
        html.AppendLine("var bounds = L.latLngBounds([companyLat, companyLon], [orderLat, orderLon]);");
        html.AppendLine("map.fitBounds(bounds, { padding: [50, 50] });");

        html.AppendLine("</script>");
        html.AppendLine("</body>");
        html.AppendLine("</html>");

        return html.ToString();
    }

    /// <summary>
    /// Escapes text before embedding into HTML.
    /// </summary>
    private static string EscapeHtml(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        return text.Replace("&", "&amp;")
                     .Replace("<", "&lt;")
                     .Replace(">", "&gt;")
          .Replace("\"", "&quot;")
              .Replace("'", "&#39;");
    }

    // ----------------- RSA Crypto helpers -----------------

    /// <summary>
    /// Ensures DAL has an RSA keypair for password encryption.
    /// BL generates and persists keys lazily if missing/invalid.
    /// </summary>
    internal static void EnsureRsaKeysExist()
    {
        var dal = DalApi.Factory.Get;
        var priv = dal.Config.RsaPrivateKeyPem;
        var pub = dal.Config.RsaPublicKeyPem;

        // If both keys are present, validate they are usable PEM values
        if (!string.IsNullOrWhiteSpace(priv) && !string.IsNullOrWhiteSpace(pub))
        {
            // Basic format check first
            if (!LooksLikePem(pub) || !LooksLikePem(priv))
            {
                RegenerateRsaKeys();
                return;
            }

            // Try importing separately to validate without risking mixed imports
            try
            {
                using var rsaPub = RSA.Create();
                rsaPub.ImportFromPem(pub);
            }
            catch
            {
                RegenerateRsaKeys();
                return;
            }

            try
            {
                using var rsaPriv = RSA.Create();
                rsaPriv.ImportFromPem(priv);
            }
            catch
            {
                RegenerateRsaKeys();
                return;
            }

            // both valid
            return;
        }

        // Generate new keypair and persist
        RegenerateRsaKeys();
    }

    // simple PEM heuristic
    private static bool LooksLikePem(string? s) => !string.IsNullOrWhiteSpace(s) && s.Contains("-----BEGIN");

    /// <summary>
    /// Generates a new RSA keypair and writes it to DAL config.
    /// </summary>
    private static (string privatePem, string publicPem) RegenerateRsaKeys()
    {
        var dal = DalApi.Factory.Get;
        using var rsa = RSA.Create(2048);
        var privatePem = rsa.ExportRSAPrivateKeyPem();
        var publicPem = rsa.ExportRSAPublicKeyPem();

        // Persist keys
        dal.Config.RsaPrivateKeyPem = privatePem;
        dal.Config.RsaPublicKeyPem = publicPem;

        return (privatePem, publicPem);
    }

    /// <summary>
    /// Encrypts plaintext using RSA public key and returns Base64.
    /// </summary>
    internal static string EncryptToBase64(string plaintext)
    {
        if (string.IsNullOrEmpty(plaintext))
            throw new BO.BlInvalidValueException("Value cannot be null or empty");

        EnsureRsaKeysExist();
        var dal = DalApi.Factory.Get;

        // Use stored public PEM if it looks valid; otherwise regenerate and use returned value
        var pubPem = dal.Config.RsaPublicKeyPem;
        if (!LooksLikePem(pubPem))
        {
            var keys = RegenerateRsaKeys();
            pubPem = keys.publicPem;
        }

        try
        {
            using var rsa = RSA.Create();
            rsa.ImportFromPem(pubPem ?? string.Empty);
            var bytes = Encoding.UTF8.GetBytes(plaintext);
            var cipher = rsa.Encrypt(bytes, RSAEncryptionPadding.OaepSHA256);
            return Convert.ToBase64String(cipher);
        }
        catch
        {
            // Try regenerating keys once and retry
            var keys = RegenerateRsaKeys();
            try
            {
                using var rsa = RSA.Create();
                rsa.ImportFromPem(keys.publicPem);
                var bytes = Encoding.UTF8.GetBytes(plaintext);
                var cipher = rsa.Encrypt(bytes, RSAEncryptionPadding.OaepSHA256);
                return Convert.ToBase64String(cipher);
            }
            catch (Exception ex)
            {
                throw new BO.BlInvalidActionException($"RSA encryption failed: {ex.Message}", ex);
            }
        }
    }

    /// <summary>
    /// Decrypts RSA Base64 into plaintext.
    /// For backward compatibility, if the value isn't Base64 or decryption fails, returns the original value.
    /// </summary>
    internal static string DecryptFromBase64(string encryptedBase64)
    {
        // If value is null or empty, return empty string (don't throw) to allow DAL entries without passwords
        if (string.IsNullOrEmpty(encryptedBase64))
            return string.Empty;

        EnsureRsaKeysExist();
        if (!IsBase64(encryptedBase64))
            return encryptedBase64;

        var dal = DalApi.Factory.Get;
        var privPem = dal.Config.RsaPrivateKeyPem;
        if (!LooksLikePem(privPem))
        {
            try
            {
                // regenerate keys and get private
                var keys = RegenerateRsaKeys();
                privPem = keys.privatePem;
            }
            catch
            {
                return encryptedBase64;
            }
        }

        try
        {
            using var rsa = RSA.Create();
            rsa.ImportFromPem(privPem ?? string.Empty);
            var cipher = Convert.FromBase64String(encryptedBase64);
            var plain = rsa.Decrypt(cipher, RSAEncryptionPadding.OaepSHA256);
            return Encoding.UTF8.GetString(plain);
        }
        catch
        {
            // If decryption fails, return the original stored value for backward compatibility
            return encryptedBase64;
        }
    }

    /// <summary>
    /// Lightweight base64 detection (used to distinguish legacy plain-text passwords).
    /// </summary>
    private static bool IsBase64(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length % 4 != 0)
            return false;

        foreach (char c in value)
        {
            bool ok =
             (c >= 'A' && c <= 'Z') ||
               (c >= 'a' && c <= 'z') ||
             (c >= '0' && c <= '9') ||
                 c == '+' || c == '/' || c == '=';
            if (!ok) return false;
        }

        return true;
    }

    /// <summary>
    /// Validates a courier object according to business rules and configured limits.
    ///
    /// Throws:
    /// - `BO.BlNullPropertyException` for missing required data
    /// - `BO.BlInvalidValueException` for invalid formats/ranges
    ///
    /// Notes:
    /// - Uses Israeli format validators already present in this class.
    /// - Enforces `Config.MaxAirDistanceKm` when provided.
    /// </summary>
    internal static void ValidateCourierForAddOrUpdate(BO.Courier courier, DalApi.IDal dal, bool isAddMode)
    {
        if (courier is null)
            throw new BO.BlNullPropertyException("Courier is required");

        // Required fields
        if (courier.Id <= 0)
            throw new BO.BlInvalidValueException("Courier ID must be a positive number");

        if (string.IsNullOrWhiteSpace(courier.Name))
            throw new BO.BlNullPropertyException("Courier name is required");

        if (string.IsNullOrWhiteSpace(courier.Phone))
            throw new BO.BlNullPropertyException("Courier phone is required");

        if (string.IsNullOrWhiteSpace(courier.Email))
            throw new BO.BlNullPropertyException("Courier email is required");

        // Format validation
        if (isAddMode && !IsValidIsraeliId(courier.Id))
            throw new BO.BlInvalidValueException($"Invalid Israeli ID: {courier.Id}");

        if (!IsValidIsraeliPhone(courier.Phone))
            throw new BO.BlInvalidValueException($"Invalid Israeli phone number format: {courier.Phone}. Must start with 0 and contain exactly 10 digits");

        if (!IsValidEmail(courier.Email))
            throw new BO.BlInvalidValueException($"Invalid email format: {courier.Email}");

        // MaxDistance rules (nullable)
        if (courier.MaxDistance.HasValue)
        {
            if (courier.MaxDistance.Value < 0)
                throw new BO.BlInvalidValueException("Maximum distance cannot be negative");

            var configMax = dal.Config.MaxAirDistanceKm;
            if (configMax.HasValue && courier.MaxDistance.Value > configMax.Value)
                throw new BO.BlInvalidValueException($"Maximum distance ({courier.MaxDistance.Value} km) exceeds system limit ({configMax.Value} km)");
        }

        // Vehicle speeds are config-driven; validate config is sane to avoid divide-by-zero later.
        if (dal.Config.CarAverageSpeedKmh <= 0 ||
         dal.Config.MotorcycleAverageSpeedKmh <= 0 ||
     dal.Config.BicycleAverageSpeedKmh <= 0 ||
   dal.Config.TruckAverageSpeedKmh <= 0)
        {
            throw new BO.BlInvalidValueException("System configuration contains invalid average speed values (must be > 0)");
        }
    }

    /// <summary>
    /// Validates an order object according to business rules and current configuration.
    ///
    /// Throws:
    /// - `BO.BlNullPropertyException` for missing required data
    /// - `BO.BlInvalidValueException` for invalid formats/ranges
    ///
    /// Notes:
    /// - Does NOT call external services.
    /// - Address validity beyond "non-empty" is checked by geocoding in `OrderManager`.
    /// </summary>
    internal static void ValidateOrderForAddOrUpdate(BO.Order order, DalApi.IDal dal)
    {
        if (order is null)
            throw new BO.BlNullPropertyException("Order is required");

        // Required fields
        if (order.OrderOpenTime == default)
            throw new BO.BlNullPropertyException("Order time is required");

        if (string.IsNullOrWhiteSpace(order.CustomerName))
            throw new BO.BlNullPropertyException("Customer name is required");

        if (string.IsNullOrWhiteSpace(order.CustomerPhone))
            throw new BO.BlNullPropertyException("Customer phone is required");

        if (string.IsNullOrWhiteSpace(order.Address))
            throw new BO.BlNullPropertyException("Delivery address is required");

        // Formats
        if (!IsValidIsraeliPhone(order.CustomerPhone))
            throw new BO.BlInvalidValueException($"Invalid customer phone number format: {order.CustomerPhone}. Must start with 0 and contain exactly 10 digits");

        // Ranges
        if (order.Weight < 0)
            throw new BO.BlInvalidValueException("Weight cannot be negative");

        // Config sanity checks (used for schedule / ETA logic)
        if (dal.Config.MaxSupplyRange <= TimeSpan.Zero)
            throw new BO.BlInvalidValueException("System configuration MaxSupplyRange must be > 0");

        if (dal.Config.RiskRange < TimeSpan.Zero)
            throw new BO.BlInvalidValueException("System configuration RiskRange cannot be negative");

        if (dal.Config.Latitude is null || dal.Config.Longitude is null)
            throw new BO.BlInvalidValueException("Company coordinates are not configured. Please set CompanyAddress (and ensure it can be geocoded) then try again.");
    }

    /// <summary>
    /// Validates system configuration values provided by the manager UI.
    ///
    /// Goal:
    /// - Prevent saving missing/invalid values (e.g., user cleared a textbox).
    /// - Keep existing behavior/logic the same; this is a guard before persisting.
    ///
    /// Notes:
    /// - CompanyAddress may be null/empty (UI allows it), but if it is empty then
    /// Latitude/Longitude must already exist (otherwise the system can't calculate distances).
    /// - RiskRange must be non-negative and should not exceed MaxSupplyRange.
    /// - Average speeds must be >0.
    /// </summary>
    internal static void ValidateConfigForUpdate(BO.Config config, DalApi.IDal dal)
    {
        if (config is null)
            throw new BO.BlNullPropertyException("Configuration is required");

        // Required manager credentials
        if (config.ManagerId <= 0)
            throw new BO.BlInvalidValueException("Manager ID must be a positive number");

        if (string.IsNullOrWhiteSpace(config.ManagerPassword))
            throw new BO.BlNullPropertyException("Manager password is required");

        // Speeds must be positive
        if (config.CarAverageSpeedKmh <= 0)
            throw new BO.BlInvalidValueException("Car average speed must be >0");
        if (config.MotorcycleAverageSpeedKmh <= 0)
            throw new BO.BlInvalidValueException("Motorcycle average speed must be >0");
        if (config.BicycleAverageSpeedKmh <= 0)
            throw new BO.BlInvalidValueException("Bicycle average speed must be >0");
        if (config.TruckAverageSpeedKmh <= 0)
            throw new BO.BlInvalidValueException("Truck average speed must be >0");

        // Ranges
        if (config.MaxSupplyRange <= TimeSpan.Zero)
            throw new BO.BlInvalidValueException("MaxSupplyRange must be >0");

        if (config.RiskRange < TimeSpan.Zero)
            throw new BO.BlInvalidValueException("RiskRange cannot be negative");

        if (config.RiskRange > config.MaxSupplyRange)
            throw new BO.BlInvalidValueException("RiskRange cannot be greater than MaxSupplyRange");

        if (config.InactivityRange < TimeSpan.Zero)
            throw new BO.BlInvalidValueException("InactivityRange cannot be negative");

        // Nullable max distance: if provided, must be positive
        if (config.MaxAirDistanceKm.HasValue && config.MaxAirDistanceKm.Value <= 0)
            throw new BO.BlInvalidValueException("MaxAirDistanceKm must be >0 when provided");

        // If user cleared the address, make sure coordinates already exist.
        // (Otherwise system will break on distance calculations.)
        if (string.IsNullOrWhiteSpace(config.CompanyAddress))
        {
            if (dal.Config.Latitude is null || dal.Config.Longitude is null)
            {
                throw new BO.BlInvalidValueException(
                "CompanyAddress is empty and company coordinates are not configured. " +
                "Please enter a valid CompanyAddress (so we can geocode it) or keep the existing address.");
            }
        }
    }

    /// <summary>
    /// UI helper: returns a list of configuration fields that are missing or invalid.
    ///
    /// Motivation:
    /// - In WPF binding, clearing a numeric textbox often results in0.
    /// - The UI wants to show a friendly "missing values" list before calling BL SetConfig.
    ///
    /// This method does NOT mutate state and does NOT change existing business rules.
    /// </summary>
    public static IEnumerable<string> GetMissingConfigFields(BO.Config? config)
    {
        if (config is null)
            return new[] { "Configuration" };

        var missing = new List<string>();

        // Required manager credentials
        if (config.ManagerId <= 0)
            missing.Add("Manager ID");
        if (string.IsNullOrWhiteSpace(config.ManagerPassword))
            missing.Add("Manager Password");

        // Speeds
        if (config.CarAverageSpeedKmh <= 0)
            missing.Add("Car Average Speed (km/h)");
        if (config.MotorcycleAverageSpeedKmh <= 0)
            missing.Add("Motorcycle Average Speed (km/h)");
        if (config.BicycleAverageSpeedKmh <= 0)
            missing.Add("Bicycle Average Speed (km/h)");
        if (config.TruckAverageSpeedKmh <= 0)
            missing.Add("Truck Average Speed (km/h)");

        // Ranges
        if (config.MaxSupplyRange <= TimeSpan.Zero)
            missing.Add("Max Supply Range");
        if (config.RiskRange < TimeSpan.Zero)
            missing.Add("Risk Range");
        if (config.InactivityRange < TimeSpan.Zero)
            missing.Add("Inactivity Range");

        // Nullable max distance: if user entered0, treat as invalid
        if (config.MaxAirDistanceKm.HasValue && config.MaxAirDistanceKm.Value <= 0)
            missing.Add("Max Air Distance (km)");

        // CompanyAddress can be empty (allowed), so not treated as missing here.
        // Company coordinates validation is handled in ValidateConfigForUpdate.

        return missing;
    }
}
