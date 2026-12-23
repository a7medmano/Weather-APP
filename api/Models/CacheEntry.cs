namespace Weather.Api.Models;

/// <summary>
/// One forecast we have already paid the weather service for. The key is the normalised place, so a
/// hundred visitors asking about Cairo cost one call every ten minutes.
/// </summary>
public class CacheEntry
{
    public string Key { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public DateTimeOffset FetchedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>A newsletter address from the footer. One row per address.</summary>
public class Subscriber
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
