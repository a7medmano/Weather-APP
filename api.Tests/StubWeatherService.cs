using System.Net;

namespace Weather.Api.Tests;

/// <summary>
/// Stands in for the weather service so a test can count the calls that actually leave the API and
/// decide what comes back. Without the count, "the cache works" is an assertion about a field in the
/// response rather than about the upstream being spared.
/// </summary>
public sealed class StubWeatherService : HttpMessageHandler
{
    private int _calls;
    private readonly List<Uri> _requested = new();

    /// <summary>How many requests reached the upstream.</summary>
    public int Calls => _calls;

    /// <summary>Every URI the API asked for, in order, for asserting what was sent.</summary>
    public IReadOnlyList<Uri> Requested => _requested;

    /// <summary>When true the stub answers 500, standing in for the weather service being down.</summary>
    public bool Fail { get; set; }

    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _calls);
        lock (_requested) _requested.Add(request.RequestUri!);

        if (Fail)
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));

        var body = """
        {
          "location": { "name": "Cairo", "region": "Al Qahirah", "country": "Egypt", "localtime": "2026-12-23 18:00" },
          "current": {
            "temp_c": 21.5, "humidity": 19, "wind_kph": 4.0, "feelslike_c": 20.1,
            "condition": { "text": "Severe smog", "icon": "//cdn.weatherapi.com/weather/64x64/night/248.png" }
          },
          "forecast": {
            "forecastday": [
              { "date": "2026-12-23",
                "day": { "maxtemp_c": 23.0, "mintemp_c": 15.0, "condition": { "text": "Sunny", "icon": "//cdn/sun.png" } } },
              { "date": "2026-12-24",
                "day": { "maxtemp_c": 24.0, "mintemp_c": 16.0, "condition": { "text": "Cloudy", "icon": "//cdn/cloud.png" } } }
            ]
          }
        }
        """;

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json")
        });
    }
}
