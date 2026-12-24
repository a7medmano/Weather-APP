using Weather.Api.Data;
using Weather.Api.Infrastructure;
using Weather.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Weather.Api.Endpoints;

public record SubscribeRequest(string? Email);

public static class WeatherEndpoints
{
    public static IEndpointRouteBuilder MapWeatherEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/weather", async (string? q, ForecastCache cache, HttpContext ctx, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(q))
            {
                await ErrorHandling.WriteProblem(ctx, StatusCodes.Status400BadRequest, "Bad request",
                    "Say which place you want the forecast for, with ?q=Cairo or ?q=30.04,31.24.");
                return Results.Empty;
            }

            // A place name is short. Anything longer is a script spending the upstream service's
            // quota and this server's time to learn that it is not a city: the probe that found this
            // sent five thousand characters and came back 404 after twenty-three seconds.
            if (q.Length > 120 || q.Any(char.IsControl))
            {
                await ErrorHandling.WriteProblem(ctx, StatusCodes.Status400BadRequest, "Bad request",
                    "A place name is at most 120 characters and cannot contain control characters.",
                    new Dictionary<string, string> { ["q"] = "Use a place name, or latitude,longitude." });
                return Results.Empty;
            }

            var (forecast, cached) = await cache.GetAsync(q, ct);
            if (forecast is null)
                return Results.Problem(title: "Not found",
                    detail: $"No forecast for '{q}'. Check the spelling, or try a nearby city.",
                    statusCode: StatusCodes.Status404NotFound);

            return Results.Ok(new
            {
                cached,
                place = forecast.Place,
                region = forecast.Region,
                country = forecast.Country,
                localTime = forecast.LocalTime,
                current = forecast.Current,
                days = forecast.Days
            });
        })
        .RequireRateLimiting("weather")
        .WithSummary("A three-day forecast for a place")
        .WithDescription("Served from a ten-minute cache; the weather service key stays on this server.");

        app.MapPost("/api/subscribe", async (SubscribeRequest body, AppDbContext db, HttpContext ctx) =>
        {
            var email = body.Email?.Trim().ToLowerInvariant() ?? string.Empty;
            var at = email.LastIndexOf('@');
            var dot = email.LastIndexOf('.');
            if (at <= 0 || dot < at + 2 || email.Any(char.IsWhiteSpace) || email.Length > 254 || dot == email.Length - 1)
            {
                await ErrorHandling.WriteProblem(ctx, StatusCodes.Status400BadRequest, "Bad request",
                    "That is not an email address.", new Dictionary<string, string> { ["email"] = "That is not an email address." });
                return Results.Empty;
            }

            var existing = await db.Subscribers.FirstOrDefaultAsync(x => x.Email == email);
            if (existing is not null)
                return Results.Ok(new { id = existing.Id, email = existing.Email, alreadySubscribed = true });

            var subscriber = new Models.Subscriber { Email = email };
            db.Subscribers.Add(subscriber);
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                var winner = await db.Subscribers.AsNoTracking().FirstAsync(x => x.Email == email);
                return Results.Ok(new { id = winner.Id, email = winner.Email, alreadySubscribed = true });
            }
            return Results.Created($"/api/subscribe/{subscriber.Id}", new { id = subscriber.Id, email = subscriber.Email, alreadySubscribed = false });
        })
        .RequireRateLimiting("subscribe")
        .WithSummary("Subscribe to the newsletter")
        .WithDescription("One row per address: submitting twice answers 'already subscribed'.");

        return app;
    }
}
