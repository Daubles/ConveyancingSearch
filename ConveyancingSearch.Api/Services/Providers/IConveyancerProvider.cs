using ConveyancingSearch.Models;

namespace ConveyancingSearch.Services.Providers;

public record ConveyancerSearchQuery(City City, LondonNeighbourhood? Neighbourhood);

/// <summary>
/// A source of conveyancer listings, e.g. a site that is scraped or an API that is called.
/// Register each implementation in DI; <see cref="ConveyancingSearchService"/> queries all of them.
/// </summary>
public interface IConveyancerProvider
{
    string Name { get; }
    
    Task<IReadOnlyList<ConveyancerSummaryDto>> SearchAsync(ConveyancerSearchQuery query, CancellationToken ct);
}
