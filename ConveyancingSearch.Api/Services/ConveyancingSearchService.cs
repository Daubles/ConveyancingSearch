using ConveyancingSearch.Models;
using ConveyancingSearch.Options;
using ConveyancingSearch.Services.Providers;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Options;

namespace ConveyancingSearch.Services;

public interface IConveyancingSearchService
{
    public Task<List<ConveyancerSummaryDto>> SearchConveyancersAsync(ConveyancerSearchRequest request,
        CancellationToken ct = default);

    public SearchOptionsDto GetSearchOptions();
}

/// <summary>
/// Validates a search, runs it against every registered <see cref="IConveyancerProvider"/> in parallel and merges
/// the results. Each provider's results are cached separately, so one failing source doesn't discard the others.
/// </summary>
public class ConveyancingSearchService(
    IEnumerable<IConveyancerProvider> providers,
    HybridCache cache,
    IOptions<ConveyancingSearchOptions> options,
    ILogger<ConveyancingSearchService> logger) : IConveyancingSearchService
{
    private readonly IReadOnlyList<IConveyancerProvider> _providers = providers.ToList();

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

    public async Task<List<ConveyancerSummaryDto>> SearchConveyancersAsync(ConveyancerSearchRequest request,
        CancellationToken ct = default)
    {
        var query = new ConveyancerSearchQuery(request.City, request.Neighbourhood);
        Validate(query);

        var searches = _providers.Select(p => SearchProviderAsync(p, query, ct)).ToList();
        var results = await Task.WhenAll(searches);

        // TODO: In theory there'd be a bunch of deduplication logic needed here for multiple providers!
        var succeeded = results.Where(r => r is not null).ToList();
        if (succeeded.Count == 0)
            throw new HttpRequestException("No conveyancer provider could complete the search.");

        return succeeded.SelectMany(r => r!).ToList();
    }

    // Returns null when the provider fails so the other providers' results can still be returned.
    private async Task<IReadOnlyList<ConveyancerSummaryDto>?> SearchProviderAsync(IConveyancerProvider provider,
        ConveyancerSearchQuery query, CancellationToken ct)
    {
        try
        {
            return await cache.GetOrCreateAsync(
                $"conveyancer-search:{provider.Name}:{query.City}:{query.Neighbourhood}",
                (provider, query),
                (state, token) => new ValueTask<IReadOnlyList<ConveyancerSummaryDto>>(
                    state.provider.SearchAsync(state.query, token)),
                _cacheOptions,
                cancellationToken: ct);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Provider {Provider} failed for {City}/{Neighbourhood}",
                provider.Name, query.City, query.Neighbourhood);
            return null;
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Provider {Provider} timed out for {City}/{Neighbourhood}",
                provider.Name, query.City, query.Neighbourhood);
            return null;
        }
    }
    
    private static void Validate(ConveyancerSearchQuery query)
    {
        if (!Enum.IsDefined(query.City))
            throw new ArgumentException($"Unsupported city. Choose one of: {string.Join(", ", Enum.GetNames<City>())}.");

        if (query.City != City.London)
        {
            if (query.Neighbourhood is not null)
                throw new ArgumentException("A neighbourhood can only be given when the city is London.");
            return;
        }

        switch (query.Neighbourhood)
        {
            case null:
                throw new ArgumentException("A neighbourhood is required when the city is London.");
            case { } n when !Enum.IsDefined(n):
                throw new ArgumentException("Unsupported London neighbourhood.");
        }
    }
}
