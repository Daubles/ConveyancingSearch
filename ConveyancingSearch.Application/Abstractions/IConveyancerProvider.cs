using ConveyancingSearch.Application.Exceptions;
using ConveyancingSearch.Domain;
using ConveyancingSearch.Domain.Locations;

namespace ConveyancingSearch.Application.Abstractions;

/// <summary>
/// A source of conveyancer listings, e.g. a site that is scraped or an API that is called.
/// Register each implementation in DI; the search service queries all of them.
/// </summary>
public interface IConveyancerProvider
{
    string Name { get; }

    /// <summary>Searches a single location; the search service fans a multi-location search out into these calls.</summary>
    /// <exception cref="ConveyancerProviderException">The provider couldn't be reached or returned an unusable response.</exception>
    Task<IReadOnlyList<ConveyancerListing>> SearchAsync(SearchLocation location, CancellationToken ct);
}
