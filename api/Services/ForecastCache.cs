using System.Text.Json;
using Weather.Api.Data;
using Weather.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Weather.Api.Services;

/// <summary>
/// Ten minutes of memory in front of the weather service: the free plan allows a limited number of
/// calls a day, and a page that asks on every keystroke would spend them in an afternoon.
/// </summary>
public class ForecastCache(AppDbContext db, WeatherClient client, ILogger<ForecastCache> logger)
{
    public static readonly TimeSpan FreshFor = TimeSpan.FromMinutes(10);

    public async Task<(Forecast? Forecast, bool Cached)> GetAsync(string query, CancellationToken ct)
    {
        var key = Normalise(query);
        var entry = await db.Cache.AsNoTracking().FirstOrDefaultAsync(c => c.Key == key, ct);
        if (entry is not null && DateTimeOffset.UtcNow - entry.FetchedAt < FreshFor)
        {
            var cached = JsonSerializer.Deserialize<Forecast>(entry.Payload);
            if (cached is not null) return (cached, true);
        }

        var fresh = await client.GetAsync(query, ct);
        if (fresh is null)
        {
            // The service refused or is down: an older forecast is better than an empty page.
            if (entry is not null)
            {
                var stale = JsonSerializer.Deserialize<Forecast>(entry.Payload);
                if (stale is not null) return (stale, true);
            }
            return (null, false);
        }

        var payload = JsonSerializer.Serialize(fresh);
        if (entry is null)
        {
            db.Cache.Add(new CacheEntry { Key = key, Payload = payload, FetchedAt = DateTimeOffset.UtcNow });
        }
        else
        {
            var tracked = await db.Cache.FirstAsync(c => c.Key == key, ct);
            tracked.Payload = payload;
            tracked.FetchedAt = DateTimeOffset.UtcNow;
        }
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Forecast refreshed for {Query}", query);
        return (fresh, false);
    }

    /// <summary>A place name or a coordinate pair, trimmed and lower-cased, is the cache key.</summary>
    private static string Normalise(string query) => query.Trim().ToLowerInvariant() switch
    {
        var q when q.Length > 120 => q[..120],
        var q => q
    };
}
