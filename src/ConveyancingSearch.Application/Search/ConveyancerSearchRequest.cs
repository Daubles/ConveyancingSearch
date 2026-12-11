using ConveyancingSearch.Domain.Locations;

namespace ConveyancingSearch.Application.Search;

/// <summary>
/// The cities to search and, when London is one of them, which of its neighbourhoods. Bound from a query string such
/// as <c>?cities=Leeds&amp;cities=London&amp;neighbourhoods=Soho&amp;neighbourhoods=Camden</c>.
/// </summary>
public record ConveyancerSearchRequest(City[] Cities, LondonNeighbourhood[] Neighbourhoods)
{
    /// <summary>
    /// The individual places to search, in the order given: each city other than London as itself, and London as each
    /// of the chosen neighbourhoods. Duplicates are removed.
    /// </summary>
    public IReadOnlyList<SearchLocation> ToLocations() =>
        Cities
            .Distinct()
            .SelectMany(city => city == City.London
                ? Neighbourhoods.Distinct().Select(n => new SearchLocation(city, n))
                : [new SearchLocation(city)])
            .ToList();
}
