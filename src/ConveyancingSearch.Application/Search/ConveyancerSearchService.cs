using ConveyancingSearch.Application.Abstractions;
using ConveyancingSearch.Application.Exceptions;
using ConveyancingSearch.Application.History;
using ConveyancingSearch.Domain.Abstractions;
using ConveyancingSearch.Domain.History;
using ConveyancingSearch.Domain.Locations;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ConveyancingSearch.Application.Search;

public interface IConveyancingSearchService
{
    /// <returns>
    /// The merged results of every location, with any locations that couldn't be searched listed alongside them, or
    /// <see cref="SearchErrors.NoProviderAvailable"/> if no location could be searched at all.
    /// </returns>
    public Task<Result<ConveyancerSearchResultDto>> SearchConveyancersAsync(ConveyancerSearchRequest request,
        CancellationToken ct = default);

    public SearchOptionsDto GetSearchOptions();
}

/// <summary>
/// Splits a search into its locations and runs each one against every registered <see cref="IConveyancerProvider"/>,
/// a few at a time, then merges the results. Each provider and location is cached separately, so one failing source
/// or location doesn't discard the others.
/// </summary>
public class ConveyancerSearchService(
    IEnumerable<IConveyancerProvider> providers,
    HybridCache cache,
    IConveyancerHistoryService conveyancerHistoryService,
    TimeProvider timeProvider,
    IOptions<ConveyancingSearchOptions> options,
    ILogger<ConveyancerSearchService> logger) : IConveyancingSearchService
{
    private readonly IReadOnlyList<IConveyancerProvider> _providers = [.. providers];

    private readonly ConveyancingSearchOptions _options = options.Value;

    private readonly HybridCacheEntryOptions _cacheOptions = new()
    {
        Expiration = options.Value.CacheDuration,
        LocalCacheExpiration = options.Value.CacheDuration
    };

    private static readonly IReadOnlyList<SearchOptionDto> Cities = Enum.GetValues<City>()
        .Select(c => new SearchOptionDto(c.ToString(), c.ToString()))
        .ToList();

    private static readonly IReadOnlyList<SearchOptionDto> LondonNeighbourhoods = Enum.GetValues<LondonNeighbourhood>()
        .Select(n => new SearchOptionDto(n.ToString(), n.ToDisplayName()))
        .OrderBy(o => o.Label, StringComparer.OrdinalIgnoreCase)
        .ToList();

    public SearchOptionsDto GetSearchOptions() => new(Cities, LondonNeighbourhoods, _options.MaxLocationsPerSearch);

    public async Task<Result<ConveyancerSearchResultDto>> SearchConveyancersAsync(ConveyancerSearchRequest request,
        CancellationToken ct)
    {
        var locations = request.ToLocations();

        // The week is part of the cache key, so take it once: every location in one search then agrees on it.
        var weekStart = SnapshotWeek.StartOf(timeProvider.GetUtcNow());

        // One slot per location, filled in as searches finish, so the results keep the order the locations were given.
        var resultsByLocation = new IReadOnlyList<ConveyancerSummaryDto>?[locations.Count];

        await Parallel.ForEachAsync(
            Enumerable.Range(0, locations.Count),
            new ParallelOptions { MaxDegreeOfParallelism = _options.MaxConcurrentSearches, CancellationToken = ct },
            async (index, token) => resultsByLocation[index] = await SearchLocationAsync(locations[index], weekStart, token));

        var failedLocations = locations
            .Where((_, index) => resultsByLocation[index] is null)
            .Select(location => location.ToDto())
            .ToList();

        if (failedLocations.Count == locations.Count)
            return SearchErrors.NoProviderAvailable;

        var conveyancers = resultsByLocation
            .Where(results => results is not null)
            .SelectMany(results => results!)
            .ToList();

        return new ConveyancerSearchResultDto(conveyancers, failedLocations);
    }

    // Returns null when every provider failed for the location, so the search can report it and carry on.
    private async Task<IReadOnlyList<ConveyancerSummaryDto>?> SearchLocationAsync(SearchLocation location,
        DateOnly weekStart, CancellationToken ct)
    {
        var searches = _providers.Select(p => SearchProviderAsync(p, location, weekStart, ct));
        var results = await Task.WhenAll(searches);

        var succeeded = results.Where(r => r is not null).ToList();
        return succeeded.Count == 0 ? null : succeeded.SelectMany(r => r!).ToList();
    }

    // Returns null when the provider fails so the other providers' results can still be returned.
    private async Task<IReadOnlyList<ConveyancerSummaryDto>?> SearchProviderAsync(IConveyancerProvider provider,
        SearchLocation location, DateOnly weekStart, CancellationToken ct)
    {
        try
        {
            // The week is part of the key so a cached entry never carries last week's new flags into this week.
            return await cache.GetOrCreateAsync(
                $"conveyancer-search:{provider.Name}:{location.City}:{location.Neighbourhood}:{weekStart:yyyy-MM-dd}",
                (service: this, provider, location, weekStart),
                (state, token) => new ValueTask<IReadOnlyList<ConveyancerSummaryDto>>(
                    state.service.SearchAndRecordAsync(state.provider, state.location, state.weekStart, token)),
                _cacheOptions,
                cancellationToken: ct);
        }
        catch (ConveyancerProviderException ex)
        {
            logger.LogWarning(ex, "Provider {Provider} failed for {Location}", provider.Name, location);
            return null;
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Provider {Provider} timed out for {Location}", provider.Name, location);
            return null;
        }
    }

    private async Task<IReadOnlyList<ConveyancerSummaryDto>> SearchAndRecordAsync(IConveyancerProvider provider,
        SearchLocation location, DateOnly weekStart, CancellationToken ct)
    {
        var results = await provider.SearchAsync(location, ct);

        // History is a nice-to-have: if the database is unavailable, return the results without new flags rather
        // than failing the search. Those unflagged results are then cached for up to CacheDuration.
        try
        {
            return await conveyancerHistoryService.RecordAndAnnotateAsync(provider.Name, location, weekStart, results, ct);
        }
        catch (Exception ex) when (ex is HistoryUnavailableException
                                   || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogWarning(ex, "Couldn't record or check history for {Provider} {Location}", provider.Name, location);
            return results.Select(r => r.ToDto(location, isNew: false)).ToList();
        }
    }
}
