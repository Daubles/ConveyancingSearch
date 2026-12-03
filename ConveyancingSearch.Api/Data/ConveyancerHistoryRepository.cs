using ConveyancingSearch.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ConveyancingSearch.Data;

/// <summary>When a branch was first and last seen in a location's weekly snapshots.</summary>
public record ConveyancerWeeks(string ConveyancerKey, DateOnly FirstWeek, DateOnly LastWeek);

public interface ISearchHistoryRepository
{
    /// <summary>
    /// For every branch ever recorded for this provider and location, the first and last week it was seen.
    /// </summary>
    Task<IReadOnlyList<ConveyancerWeeks>> GetLocationHistoryAsync(string provider, City city,
        LondonNeighbourhood? neighbourhood, CancellationToken ct);

    /// <summary>
    /// Saves the snapshot and its entries. Returns false if a snapshot for the same provider, location and week is
    /// already stored.
    /// </summary>
    Task<bool> TryAddSnapshotAsync(SearchSnapshot snapshot, CancellationToken ct);
}

/// <remarks>
/// Each call creates and disposes its own context rather than using a scoped one: this runs inside HybridCache's
/// factory, which can keep running for other waiting callers after the request that started it has ended and its
/// scope has been disposed.
/// </remarks>
public class ConveyancerHistoryRepository(IDbContextFactory<ConveyancingSearchDbContext> dbFactory)
    : ISearchHistoryRepository
{
    public async Task<IReadOnlyList<ConveyancerWeeks>> GetLocationHistoryAsync(string provider, City city,
        LondonNeighbourhood? neighbourhood, CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        return await db.SnapshotEntries
            .Where(e => e.Snapshot.Provider == provider
                        && e.Snapshot.City == city
                        && e.Snapshot.Neighbourhood == neighbourhood)
            .GroupBy(e => e.ConveyancerKey)
            .Select(g => new ConveyancerWeeks(
                g.Key,
                g.Min(e => e.Snapshot.WeekStart),
                g.Max(e => e.Snapshot.WeekStart)))
            .ToListAsync(ct);
    }

    public async Task<bool> TryAddSnapshotAsync(SearchSnapshot snapshot, CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.SearchSnapshots.Add(snapshot);

        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
                                           {
                                               SqlState: PostgresErrorCodes.UniqueViolation
                                           })
        {
            return false;
        }
    }
}
