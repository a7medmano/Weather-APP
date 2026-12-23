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
