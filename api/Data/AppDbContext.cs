using Microsoft.EntityFrameworkCore;
using Weather.Api.Models;

namespace Weather.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<CacheEntry> Cache => Set<CacheEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var cache = modelBuilder.Entity<CacheEntry>();
        cache.HasKey(c => c.Key);
        cache.Property(c => c.Key).HasMaxLength(120);
        cache.Property(c => c.Payload).IsRequired();
        cache.HasIndex(c => c.FetchedAt);
    }
}
