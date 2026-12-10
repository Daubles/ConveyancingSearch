using System.Data.Common;
using ConveyancingSearch.Application.Abstractions;
using ConveyancingSearch.Application.Exceptions;
using ConveyancingSearch.Domain.History;
using ConveyancingSearch.Domain.Locations;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ConveyancingSearch.Infrastructure.Persistence;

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
        try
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
        catch (Exception ex) when (IsDatabaseFailure(ex))
        {
            throw new HistoryUnavailableException("Couldn't read search history.", ex);
        }
    }

    public async Task<bool> TryAddSnapshotAsync(SearchSnapshot snapshot, CancellationToken ct)
    {
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            db.SearchSnapshots.Add(snapshot);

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
        catch (Exception ex) when (IsDatabaseFailure(ex))
        {
            throw new HistoryUnavailableException("Couldn't save search snapshot.", ex);
        }
    }

    private static bool IsDatabaseFailure(Exception ex) =>
        ex is DbException or DbUpdateException or InvalidOperationException { InnerException: DbException };
}
