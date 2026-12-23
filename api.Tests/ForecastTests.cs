using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Weather.Api.Data;
using Weather.Api.Services;
using Xunit;

namespace Weather.Api.Tests;

/// <summary>
/// Each test names the failure it would catch. The cache tests count requests to the upstream, not
/// fields in the response: "cached: true" would still be true if the API called the service and
/// ignored the answer.
/// </summary>
public sealed class ForecastTests : IDisposable
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    /// <summary>
    /// A fresh host per test: its own empty database and its own call counter, so a forecast cached
    /// by one test can never make another test pass.
    /// </summary>
    public ForecastTests()
    {
        _factory = new ApiFactory();
        _client = _factory.CreateClient();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    /// <summary>Protects the free plan: a second identical request must not reach the weather service.</summary>
    [Fact]
    public async Task A_second_identical_request_never_reaches_the_weather_service()
    {
        var first = await _client.GetAsync("/api/weather?q=Cairo");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(1, _factory.Upstream.Calls);

        var second = await _client.GetAsync("/api/weather?q=Cairo");
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        Assert.Equal(1, _factory.Upstream.Calls);
        var body = await second.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.True(body!.ContainsKey("cached"));
        Assert.Equal("True", body["cached"].ToString());
    }

    /// <summary>Protects the cache key: "cairo" and "Cairo " are the same place, so they share one call.</summary>
    [Fact]
    public async Task The_cache_key_ignores_case_and_surrounding_space()
    {
        await _client.GetAsync("/api/weather?q=Cairo");
        await _client.GetAsync("/api/weather?q=cairo");
        await _client.GetAsync("/api/weather?q=%20Cairo%20");

        Assert.Equal(1, _factory.Upstream.Calls);
    }

    /// <summary>
    /// Protects degradation: when the weather service fails and the cache has gone stale, the visitor
    /// gets the older forecast rather than an error page.
    /// </summary>
    [Fact]
    public async Task A_stale_forecast_is_served_when_the_weather_service_is_down()
    {
        var query = "Alexandria";
        var warm = await _client.GetAsync($"/api/weather?q={query}");
        Assert.Equal(HttpStatusCode.OK, warm.StatusCode);

        await ExpireCacheEntry(query);

        _factory.Upstream.Fail = true;
        var stale = await _client.GetAsync($"/api/weather?q={query}");

        Assert.Equal(HttpStatusCode.OK, stale.StatusCode);
        var body = await stale.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.Equal("True", body!["cached"].ToString());
        Assert.Contains("Cairo", await stale.Content.ReadAsStringAsync());
    }

    /// <summary>
    /// Protects the empty-cache case: with nothing to fall back on the API answers a problem document
    /// saying it has no forecast, not a 500 and not a hang.
    /// </summary>
    [Fact]
    public async Task With_nothing_cached_an_upstream_failure_is_a_404_problem_document()
    {
        _factory.Upstream.Fail = true;
        var answer = await _client.GetAsync("/api/weather?q=Giza");

        Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
        Assert.Equal("application/problem+json", answer.Content.Headers.ContentType?.MediaType);
    }

    /// <summary>Protects the contract the page reads: the shape of a forecast.</summary>
    [Fact]
    public async Task A_forecast_carries_the_place_the_current_weather_and_the_days()
    {
        var answer = await _client.GetAsync("/api/weather?q=Luxor");
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);

        using var doc = JsonDocument.Parse(await answer.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        Assert.Equal("Cairo", root.GetProperty("place").GetString());
        Assert.Equal(21.5, root.GetProperty("current").GetProperty("tempC").GetDouble());
        Assert.Equal(2, root.GetProperty("days").GetArrayLength());
        Assert.Equal("Sunny", root.GetProperty("days")[0].GetProperty("condition").GetString());
    }

    /// <summary>Protects the empty input: asking for a forecast with no place is a 400, not a 404.</summary>
    [Theory]
    [InlineData("/api/weather")]
    [InlineData("/api/weather?q=")]
    [InlineData("/api/weather?q=%20%20")]
    public async Task Asking_without_a_place_is_a_400(string url)
    {
        var answer = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        Assert.Equal("application/problem+json", answer.Content.Headers.ContentType?.MediaType);
        Assert.Equal(0, _factory.Upstream.Calls);
    }

    /// <summary>
    /// Protects the query path against injection-shaped input: the place name reaches the upstream
    /// escaped, and the API answers rather than failing. If the name were concatenated into the URL
    /// this test would see a raw quote or a 500.
    /// </summary>
    [Theory]
    [InlineData("Cairo'--")]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("Cairo&days=99")]
    [InlineData("../../etc/passwd")]
    public async Task A_hostile_place_name_is_sent_escaped_and_answered(string place)
    {
        var before = _factory.Upstream.Calls;
        var answer = await _client.GetAsync($"/api/weather?q={Uri.EscapeDataString(place)}");

        Assert.True(answer.StatusCode is HttpStatusCode.OK or HttpStatusCode.NotFound);
        Assert.Equal(before + 1, _factory.Upstream.Calls);

        // AbsoluteUri keeps the escaping; ToString() unescapes for display, which is what made an
        // earlier version of this test fail while the escaping was correct all along.
        var sent = _factory.Upstream.Requested[^1].AbsoluteUri;
        Assert.DoesNotContain("'", sent);
        Assert.DoesNotContain("<script>", sent);
        Assert.DoesNotContain("</script>", sent);
        Assert.DoesNotContain("days=99", sent);
        // Only the case that actually carries a '<' can prove the escaping, so the check follows the input.
        if (place.Contains('<')) Assert.Contains("%3C", sent, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Protects the key: an absurdly long place name is refused or trimmed, never a 500.</summary>
    [Fact]
    public async Task An_absurdly_long_place_name_does_not_break_the_request()
    {
        var place = new string('a', 5000);
        var answer = await _client.GetAsync($"/api/weather?q={place}");

        Assert.True(answer.StatusCode is HttpStatusCode.OK or HttpStatusCode.NotFound or HttpStatusCode.BadRequest);
        Assert.NotEqual(HttpStatusCode.InternalServerError, answer.StatusCode);
    }

    /// <summary>Protects the health contract the deploy proof reads.</summary>
    [Fact]
    public async Task Health_answers_ok_and_names_its_storage()
    {
        var answer = await _client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);

        var body = await answer.Content.ReadAsStringAsync();
        Assert.Contains("storage", body);
        Assert.Contains("weatherKey", body);
    }

    /// <summary>
    /// Protects the weather service's daily allowance: the policy is thirty requests a minute per
    /// address, so the thirty-first is refused instead of spending the allowance. This is the test
    /// that could not pass while the attribute sat on the newsletter endpoint by mistake.
    /// </summary>
    [Fact]
    public async Task The_forecast_endpoint_stops_after_thirty_requests_in_a_minute()
    {
        for (var i = 0; i < 30; i++)
        {
            var allowed = await _client.GetAsync($"/api/weather?q=place{i}");
            Assert.NotEqual(HttpStatusCode.TooManyRequests, allowed.StatusCode);
        }

        var callsBefore = _factory.Upstream.Calls;
        var refused = await _client.GetAsync("/api/weather?q=one-too-many");

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Equal(callsBefore, _factory.Upstream.Calls);
        Assert.True(refused.Headers.Contains("Retry-After"));
    }

    /// <summary>
    /// Protects the write path from a script: five subscriptions in ten minutes are accepted, the
    /// sixth is refused, and the refused request leaves no row behind.
    /// </summary>
    [Fact]
    public async Task A_sixth_subscription_in_ten_minutes_is_refused_and_stores_nothing()
    {
        for (var i = 0; i < 5; i++)
        {
            var created = await _client.PostAsJsonAsync("/api/subscribe", new { email = $"person{i}@example.com" });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }

        var refused = await _client.PostAsJsonAsync("/api/subscribe", new { email = "sixth@example.com" });
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(5, await db.Subscribers.CountAsync());
    }

    /// <summary>
    /// Protects visitors from each other: the limit is per caller, not one bucket for everyone. Keyed
    /// on the socket address (the edge proxy, in production) one person's thirty requests refused
    /// everybody else for a minute, which is worse than having no limit at all.
    /// </summary>
    [Fact]
    public async Task One_caller_exhausting_the_limit_does_not_refuse_another()
    {
        for (var i = 0; i < 30; i++)
        {
            var allowed = await AskAs("198.51.100.1");
            Assert.NotEqual(HttpStatusCode.TooManyRequests, allowed.StatusCode);
        }

        var refused = await AskAs("198.51.100.1");
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);

        var someoneElse = await AskAs("198.51.100.2");
        Assert.Equal(HttpStatusCode.OK, someoneElse.StatusCode);
    }

    /// <summary>Asks for the same place as one particular visitor, by the header the edge sets.</summary>
    private Task<HttpResponseMessage> AskAs(string caller)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/weather?q=Cairo");
        request.Headers.Add("CF-Connecting-IP", caller);
        return _client.SendAsync(request);
    }

    /// <summary>
    /// Moves one cache entry past the ten-minute window, so the next request has to reach the
    /// upstream. Doing it in the database keeps the test honest about the real TTL rather than
    /// shortening it for the test.
    /// </summary>
    private async Task ExpireCacheEntry(string query)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var key = query.Trim().ToLowerInvariant();
        var entry = await db.Cache.FirstAsync(c => c.Key == key);
        entry.FetchedAt = DateTimeOffset.UtcNow - ForecastCache.FreshFor - TimeSpan.FromMinutes(1);
        await db.SaveChangesAsync();
    }

}
