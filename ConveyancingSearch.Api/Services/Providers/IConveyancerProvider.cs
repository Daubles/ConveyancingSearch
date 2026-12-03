using ConveyancingSearch.Models;

namespace ConveyancingSearch.Services.Providers;

/// <summary>
/// A source of conveyancer listings, e.g. a site that is scraped or an API that is called.
/// Register each implementation in DI; <see cref="ConveyancerSearchService"/> queries all of them.
/// </summary>
public interface IConveyancerProvider
{
    string Name { get; }
    
    Task<IReadOnlyList<ConveyancerListing>> SearchAsync(ConveyancerSearchQuery query, CancellationToken ct);
}
