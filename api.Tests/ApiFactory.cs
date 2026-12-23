using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Weather.Api.Services;

namespace Weather.Api.Tests;

/// <summary>
/// Hosts the real API in process against a throwaway SQLite file, with the upstream weather service
/// replaced by <see cref="StubWeatherService"/>. Every test gets its own database, so a cached
/// forecast from one test can never make another test pass.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"weather-tests-{Guid.NewGuid():N}.db");

    /// <summary>The stub the tests count calls on.</summary>
    public StubWeatherService Upstream { get; } = new();

    /// <summary>
    /// The API reads its key and connection string while the builder is being configured, before any
    /// factory hook can run, so they are set as process environment variables here.
    /// </summary>
    public ApiFactory()
    {
        Environment.SetEnvironmentVariable("WEATHERAPI_KEY", "test-key-not-a-real-one");
        Environment.SetEnvironmentVariable("DATABASE_URL", null);
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", $"Data Source={_databasePath}");
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient<WeatherClient>().ConfigurePrimaryHttpMessageHandler(() => Upstream);
        });
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Upstream.Dispose();
        if (disposing && File.Exists(_databasePath)) File.Delete(_databasePath);
    }
}
