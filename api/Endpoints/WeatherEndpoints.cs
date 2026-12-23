using Weather.Api.Data;
using Weather.Api.Infrastructure;
using Weather.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Weather.Api.Endpoints;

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
        .WithSummary("A three-day forecast for a place")
        .WithDescription("Served from a ten-minute cache; the weather service key stays on this server.");

        return app;
    }
}
