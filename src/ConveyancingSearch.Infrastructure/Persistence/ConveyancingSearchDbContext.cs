using ConveyancingSearch.Domain.History;
using Microsoft.EntityFrameworkCore;

namespace ConveyancingSearch.Infrastructure.Persistence;

public class ConveyancingSearchDbContext(DbContextOptions<ConveyancingSearchDbContext> options) : DbContext(options)
{
    public const string ConnectionStringName = "ConveyancingHistory";

    public DbSet<SearchSnapshot> SearchSnapshots => Set<SearchSnapshot>();

    public DbSet<SnapshotEntry> SnapshotEntries => Set<SnapshotEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SearchSnapshot>(snapshot =>
        {
            snapshot.Property(s => s.Provider).HasMaxLength(100);
            snapshot.Property(s => s.City).HasConversion<string>().HasMaxLength(50);
            snapshot.Property(s => s.Neighbourhood).HasConversion<string>().HasMaxLength(50);

            // One snapshot per location per week. Non-London searches have no neighbourhood, so nulls must
            // count as equal here or the same week could be stored twice.
            snapshot.HasIndex(s => new { s.Provider, s.City, s.Neighbourhood, s.WeekStart })
                .IsUnique()
                .AreNullsDistinct(false);

            snapshot.HasMany(s => s.Entries)
                .WithOne(e => e.Snapshot)
                .HasForeignKey(e => e.SnapshotId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SnapshotEntry>(entry =>
        {
            entry.Property(e => e.ConveyancerKey).HasMaxLength(300);
            entry.Property(e => e.Name).HasMaxLength(100);
            entry.Property(e => e.Address).HasMaxLength(200);
            entry.Property(e => e.PhoneNumber).HasMaxLength(30);

            entry.HasIndex(e => new { e.SnapshotId, e.ConveyancerKey }).IsUnique();
            entry.HasIndex(e => e.ConveyancerKey);
        });
    }
}
