using ConveyancingSearch.Application.Exceptions;
using ConveyancingSearch.Application.Search;
using ConveyancingSearch.Domain;

namespace ConveyancingSearch.Application.Abstractions;

/// <summary>
/// A source of conveyancer listings, e.g. a site that is scraped or an API that is called.
/// Register each implementation in DI; the search service queries all of them.
/// </summary>
public interface IConveyancerProvider
{
    string Name { get; }

    /// <exception cref="ConveyancerProviderException">The provider couldn't be reached or returned an unusable response.</exception>
    Task<IReadOnlyList<ConveyancerListing>> SearchAsync(ConveyancerSearchRequest request, CancellationToken ct);
}
