using Microsoft.EntityFrameworkCore;
using Weather.Api.Models;

namespace Weather.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<CacheEntry> Cache => Set<CacheEntry>();
    public DbSet<Subscriber> Subscribers => Set<Subscriber>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var cache = modelBuilder.Entity<CacheEntry>();
        cache.HasKey(c => c.Key);
        cache.Property(c => c.Key).HasMaxLength(120);
        cache.Property(c => c.Payload).IsRequired();
        cache.HasIndex(c => c.FetchedAt);

        var subscriber = modelBuilder.Entity<Subscriber>();
        subscriber.HasKey(s => s.Id);
        subscriber.Property(s => s.Email).HasMaxLength(254).IsRequired();
        // One address, one row: the database decides, not the check before the insert.
        subscriber.HasIndex(s => s.Email).IsUnique();
    }
}
