using ConveyancingSearch.Domain.Abstractions;
using ConveyancingSearch.Domain.Locations;

namespace ConveyancingSearch.Application.Search;

public record ConveyancerSearchRequest(City City, LondonNeighbourhood? Neighbourhood)
{
    /// <summary>
    /// Checks the location is one that can be searched: London needs a neighbourhood, other cities must not have one.
    /// </summary>
    public Result Validate()
    {
        if (!Enum.IsDefined(City))
            return SearchErrors.UnsupportedCity;

        if (City != City.London)
            return Neighbourhood is null ? Result.Success() : SearchErrors.NeighbourhoodNotAllowed;

        return Neighbourhood switch
        {
            null => SearchErrors.NeighbourhoodRequired,
            { } n when !Enum.IsDefined(n) => SearchErrors.UnsupportedNeighbourhood,
            _ => Result.Success()
        };
    }
}
