using ConveyancingSearch.Application.Exceptions;
using ConveyancingSearch.Domain.History;
using ConveyancingSearch.Domain.Locations;

namespace ConveyancingSearch.Application.Abstractions;

/// <summary>When a branch was first and last seen in a location's weekly snapshots.</summary>
public record ConveyancerWeeks(string ConveyancerKey, DateOnly FirstWeek, DateOnly LastWeek);

/// <remarks>Implementations throw <see cref="HistoryUnavailableException"/> when the store can't be used.</remarks>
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
