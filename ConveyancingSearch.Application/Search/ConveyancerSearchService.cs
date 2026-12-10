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
    /// The merged results, or a validation error if the request isn't a searchable location, or
    /// <see cref="SearchErrors.NoProviderAvailable"/> if every provider failed.
    /// </returns>
    public Task<Result<List<ConveyancerSummaryDto>>> SearchConveyancersAsync(ConveyancerSearchRequest request,
        CancellationToken ct = default);

    public SearchOptionsDto GetSearchOptions();
}

/// <summary>
/// Validates a search, runs it against every registered <see cref="IConveyancerProvider"/> in parallel and merges
/// the results. Each provider's results are cached separately, so one failing source doesn't discard the others.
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

    private readonly HybridCacheEntryOptions _cacheOptions = new()
    {
        Expiration = options.Value.CacheDuration,
        LocalCacheExpiration = options.Value.CacheDuration
    };

    private static readonly SearchOptionsDto SearchOptions = new(
        Cities: Enum.GetValues<City>()
            .Select(c => new SearchOptionDto(c.ToString(), c.ToString()))
            .ToList(),
        LondonNeighbourhoods: Enum.GetValues<LondonNeighbourhood>()
            .Select(n => new SearchOptionDto(n.ToString(), n.ToDisplayName()))
            .OrderBy(o => o.Label, StringComparer.OrdinalIgnoreCase)
            .ToList());

    public SearchOptionsDto GetSearchOptions() => SearchOptions;

    public async Task<Result<List<ConveyancerSummaryDto>>> SearchConveyancersAsync(ConveyancerSearchRequest request,
        CancellationToken ct = default)
    {
        var validation = request.Validate();
        if (validation.IsFailure)
            return validation.Error;

        var searches = _providers.Select(p => SearchProviderAsync(p, request, ct)).ToList();
        var results = await Task.WhenAll(searches);
        
        var succeeded = results.Where(r => r is not null).ToList();
        if (succeeded.Count == 0)
            return SearchErrors.NoProviderAvailable;

        return succeeded.SelectMany(r => r!).ToList();
    }

    // Returns null when the provider fails so the other providers' results can still be returned.
    private async Task<IReadOnlyList<ConveyancerSummaryDto>?> SearchProviderAsync(IConveyancerProvider provider,
        ConveyancerSearchRequest request, CancellationToken ct)
    {
        // The week is part of the key so a cached entry never carries last week's new flags into this week.
        var weekStart = SnapshotWeek.StartOf(timeProvider.GetUtcNow());

        try
        {
            return await cache.GetOrCreateAsync(
                $"conveyancer-search:{provider.Name}:{request.City}:{request.Neighbourhood}:{weekStart:yyyy-MM-dd}",
                (service: this, provider, request, weekStart),
                (state, token) => new ValueTask<IReadOnlyList<ConveyancerSummaryDto>>(
                    state.service.SearchAndRecordAsync(state.provider, state.request, state.weekStart, token)),
                _cacheOptions,
                cancellationToken: ct);
        }
        catch (ConveyancerProviderException ex)
        {
            logger.LogWarning(ex, "Provider {Provider} failed for {City}/{Neighbourhood}",
                provider.Name, request.City, request.Neighbourhood);
            return null;
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Provider {Provider} timed out for {City}/{Neighbourhood}",
                provider.Name, request.City, request.Neighbourhood);
            return null;
        }
    }
    
    private async Task<IReadOnlyList<ConveyancerSummaryDto>> SearchAndRecordAsync(IConveyancerProvider provider,
        ConveyancerSearchRequest request, DateOnly weekStart, CancellationToken ct)
    {
        var results = await provider.SearchAsync(request, ct);

        // History is a nice-to-have: if the database is unavailable, return the results without new flags rather
        // than failing the search. Those unflagged results are then cached for up to CacheDuration.
        try
        {
            return await conveyancerHistoryService.RecordAndAnnotateAsync(provider.Name, request, weekStart, results, ct);
        }
        catch (Exception ex) when (ex is HistoryUnavailableException
                                   || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogWarning(ex, "Couldn't record or check history for {Provider} {City}/{Neighbourhood}",
                provider.Name, request.City, request.Neighbourhood);
            return results.Select(r => r.ToDto(isNew: false)).ToList();
        }
    }
}
