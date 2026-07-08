using Microsoft.EntityFrameworkCore;
using PrinzipPriceWatcher.Domain.Entities;

namespace PrinzipPriceWatcher.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Subscription> Subscriptions => Set<Subscription>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var subscription = modelBuilder.Entity<Subscription>();

        subscription.HasKey(s => s.Id);

        subscription.Property(s => s.Url)
            .HasMaxLength(2048)
            .IsRequired();

        subscription.Property(s => s.Email)
            .HasMaxLength(320)
            .IsRequired();

        subscription.Property(s => s.LastKnownPrice)
            .HasPrecision(18, 2);

        subscription.HasIndex(s => new { s.Url, s.Email })
            .IsUnique();
    }
}
