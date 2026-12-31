using System.Globalization;
using System.Text.Json;

class Program
{
    static async Task<int> Main()
    {
        using HttpClient client = new();

        try
        {
            Location location = await GetLocation(client);
            string weather = await GetWeather(client, location);
            Console.WriteLine($"Current weather near {location.Name} is {weather}");
            return 0;
        }
        catch (HttpRequestException ex)
        {
            Console.Error.WriteLine($"Unable to retrieve location or weather: {ex.Message}");
        }
        catch (JsonException ex)
        {
            Console.Error.WriteLine($"Invalid location response: {ex.Message}");
        }
        catch (InvalidDataException ex)
        {
            Console.Error.WriteLine($"Unable to determine location: {ex.Message}");
        }
        catch (TaskCanceledException)
        {
            Console.Error.WriteLine("The location or weather request timed out.");
        }

        return 1;
    }

    static async Task<Location> GetLocation(HttpClient client)
    {
        using JsonDocument response = JsonDocument.Parse(await client.GetStringAsync("https://ipwho.is/"));
        JsonElement data = response.RootElement;
        if (data.ValueKind != JsonValueKind.Object ||
            !data.TryGetProperty("success", out JsonElement success) ||
            success.ValueKind != JsonValueKind.True)
        {
            throw new InvalidDataException("The IP geolocation service could not determine a location.");
        }

        if (!data.TryGetProperty("latitude", out JsonElement latitudeElement) ||
            latitudeElement.ValueKind != JsonValueKind.Number ||
            !latitudeElement.TryGetDouble(out double latitude) || !double.IsFinite(latitude) || latitude is < -90 or > 90 ||
            !data.TryGetProperty("longitude", out JsonElement longitudeElement) ||
            longitudeElement.ValueKind != JsonValueKind.Number ||
            !longitudeElement.TryGetDouble(out double longitude) || !double.IsFinite(longitude) || longitude is < -180 or > 180)
        {
            throw new InvalidDataException("The IP geolocation service returned invalid coordinates.");
        }

        string[] nameParts = new[] { "city", "region", "country" }
            .Select(key => data.TryGetProperty(key, out JsonElement value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value!)
            .ToArray();

        string name = nameParts.Length > 0
            ? string.Join(", ", nameParts)
            : FormattableString.Invariant($"{latitude}, {longitude}");
        return new Location(name, latitude, longitude);
    }

    static Task<string> GetWeather(HttpClient client, Location location)
    {
        string latitude = location.Latitude.ToString(CultureInfo.InvariantCulture);
        string longitude = location.Longitude.ToString(CultureInfo.InvariantCulture);
        string url = $"https://api.open-meteo.com/v1/forecast?latitude={latitude}&longitude={longitude}" +
            "&current=temperature_2m,relative_humidity_2m,wind_speed_10m&temperature_unit=fahrenheit&wind_speed_unit=mph&timezone=auto";
        return client.GetStringAsync(url);
    }

    record Location(string Name, double Latitude, double Longitude);
}
