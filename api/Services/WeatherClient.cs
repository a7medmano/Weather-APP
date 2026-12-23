using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Weather.Api.Services;

public class WeatherOptions
{
    public string Key { get; init; } = string.Empty;
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Key);

    public static WeatherOptions FromEnvironment()
    {
        // The key the browser used to carry in js/main.js. It is read here, on the server, and never
        // leaves it: the page asks this API, and this API asks the weather service.
        var key = Environment.GetEnvironmentVariable("WEATHERAPI_KEY")
                  ?? Environment.GetEnvironmentVariable("WEATHER_API_KEY")
                  ?? string.Empty;
        return new WeatherOptions { Key = key };
    }
}

/// <summary>The forecast, trimmed to what the page shows.</summary>
public record DayForecast(string Date, double MaxC, double MinC, string Condition, string Icon);
public record CurrentWeather(double TempC, string Condition, string Icon, double FeelsLikeC, int Humidity, double WindKph);
public record Forecast(string Place, string Region, string Country, string LocalTime, CurrentWeather Current, DayForecast[] Days);

public class WeatherClient(HttpClient http, WeatherOptions options, ILogger<WeatherClient> logger)
{
    public async Task<Forecast?> GetAsync(string query, CancellationToken ct)
    {
        if (!options.IsConfigured)
        {
            logger.LogWarning("WEATHERAPI_KEY is not set; the forecast cannot be read");
            return null;
        }

        var url = $"https://api.weatherapi.com/v1/forecast.json?key={Uri.EscapeDataString(options.Key)}" +
                  $"&q={Uri.EscapeDataString(query)}&days=3&aqi=no&alerts=no";
        using var response = await http.GetAsync(url, ct);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Weather service answered {Status} for {Query}", (int)response.StatusCode, query);
            return null;
        }

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var root = doc.RootElement;
        if (!root.TryGetProperty("location", out var location) || !root.TryGetProperty("current", out var current))
            return null;

        var days = new List<DayForecast>();
        if (root.TryGetProperty("forecast", out var forecast) && forecast.TryGetProperty("forecastday", out var list))
        {
            foreach (var day in list.EnumerateArray())
            {
                var dayInfo = day.GetProperty("day");
                days.Add(new DayForecast(
                    day.GetProperty("date").GetString() ?? string.Empty,
                    dayInfo.GetProperty("maxtemp_c").GetDouble(),
                    dayInfo.GetProperty("mintemp_c").GetDouble(),
                    dayInfo.GetProperty("condition").GetProperty("text").GetString() ?? string.Empty,
                    dayInfo.GetProperty("condition").GetProperty("icon").GetString() ?? string.Empty));
            }
        }

        return new Forecast(
            location.GetProperty("name").GetString() ?? string.Empty,
            location.TryGetProperty("region", out var region) ? region.GetString() ?? string.Empty : string.Empty,
            location.GetProperty("country").GetString() ?? string.Empty,
            location.GetProperty("localtime").GetString() ?? string.Empty,
            new CurrentWeather(
                current.GetProperty("temp_c").GetDouble(),
                current.GetProperty("condition").GetProperty("text").GetString() ?? string.Empty,
                current.GetProperty("condition").GetProperty("icon").GetString() ?? string.Empty,
                current.GetProperty("feelslike_c").GetDouble(),
                current.GetProperty("humidity").GetInt32(),
                current.GetProperty("wind_kph").GetDouble()),
            days.ToArray());
    }
}
