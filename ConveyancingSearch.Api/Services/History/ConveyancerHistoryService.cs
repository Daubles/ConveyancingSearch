using ConveyancingSearch.Data;
using ConveyancingSearch.Models;

namespace ConveyancingSearch.Services.History;

public interface IConveyancerHistoryService
{
    /// <summary>
    /// Stores <paramref name="results"/> as this week's snapshot for the location if the week hasn't been stored yet,
    /// and returns them as DTOs with <see cref="ConveyancerSummaryDto.IsNew"/> set from earlier weeks.
    /// </summary>
    Task<IReadOnlyList<ConveyancerSummaryDto>> RecordAndAnnotateAsync(string provider, ConveyancerSearchQuery query,
        DateOnly weekStart, IReadOnlyList<ConveyancerListing> results, CancellationToken ct);
}

/// <summary>
/// Keeps one snapshot of results per provider, location and week, and flags branches that weren't in any earlier
/// week for that location.
/// </summary>
public class ConveyancerHistoryService(
    ISearchHistoryRepository repository,
    TimeProvider timeProvider,
    ILogger<ConveyancerHistoryService> logger) : IConveyancerHistoryService
{
    public static DateOnly WeekStartOf(DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var daysSinceMonday = ((int)today.DayOfWeek + 6) % 7;
        return today.AddDays(-daysSinceMonday);
    }

    public async Task<IReadOnlyList<ConveyancerSummaryDto>> RecordAndAnnotateAsync(string provider,
        ConveyancerSearchQuery query, DateOnly weekStart, IReadOnlyList<ConveyancerListing> results,
        CancellationToken ct)
    {
        // One query gives everything needed: when each branch was first seen, whether there's any history from
        // before this week, and whether this week has already been stored.
        var history = await repository.GetLocationHistoryAsync(provider, query.City, query.Neighbourhood, ct);

        var seenBeforeThisWeek = history
            .Where(h => h.FirstWeek < weekStart)
            .Select(h => h.ConveyancerKey)
            .ToHashSet();
        var recordedThisWeek = history.Any(h => h.LastWeek >= weekStart);

        if (!recordedThisWeek && results.Count > 0)
            await RecordSnapshotAsync(provider, query, weekStart, results, ct);

        // With no earlier weeks to compare against everything would look new, so flag nothing until the location
        // has a baseline.
        var hasBaseline = seenBeforeThisWeek.Count > 0;

        return results
            .Select(r => r.ToDto(isNew: hasBaseline && !seenBeforeThisWeek.Contains(r.Key)))
            .ToList();
    }

    private async Task RecordSnapshotAsync(string provider, ConveyancerSearchQuery query, DateOnly weekStart,
        IReadOnlyList<ConveyancerListing> results, CancellationToken ct)
    {
        var snapshot = new SearchSnapshot
        {
            Provider = provider,
            City = query.City,
            Neighbourhood = query.Neighbourhood,
            WeekStart = weekStart,
            CapturedAt = timeProvider.GetUtcNow(),
            // A provider can list the same branch twice on one page; only one entry per branch is kept.
            Entries = results
                .DistinctBy(r => r.Key)
                .Select(r => new SnapshotEntry
                {
                    ConveyancerKey = r.Key,
                    Name = r.Name,
                    Address = r.Address,
                    PhoneNumber = r.PhoneNumber,
                    Rating = r.Rating,
                    ReviewCount = r.ReviewCount
                })
                .ToList()
        };

        if (await repository.TryAddSnapshotAsync(snapshot, ct))
        {
            logger.LogInformation("Recorded {Count} results from {Provider} for {City}/{Neighbourhood}, week of {Week}",
                snapshot.Entries.Count, provider, query.City, query.Neighbourhood, weekStart);
        }
        else
        {
            // Another request stored this week's snapshot between our read and write; theirs stands.
            logger.LogDebug("Snapshot for {Provider} {City}/{Neighbourhood}, week of {Week} was already recorded",
                provider, query.City, query.Neighbourhood, weekStart);
        }
    }
}
