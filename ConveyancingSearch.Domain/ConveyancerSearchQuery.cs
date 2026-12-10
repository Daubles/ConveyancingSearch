using ConveyancingSearch.Domain.Abstractions;
using ConveyancingSearch.Domain.Locations;

namespace ConveyancingSearch.Domain;

public record ConveyancerSearchQuery(City City, LondonNeighbourhood? Neighbourhood)
{
    /// <summary>
    /// Checks the location is one that can be searched: London needs a neighbourhood, other cities must not have one.
    /// </summary>
    public Result Validate()
    {
        if (!Enum.IsDefined(City))
            return Errors.UnsupportedCity;

        if (City != City.London)
            return Neighbourhood is null ? Result.Success() : Errors.NeighbourhoodNotAllowed;

        return Neighbourhood switch
        {
            null => Errors.NeighbourhoodRequired,
            { } n when !Enum.IsDefined(n) => Errors.UnsupportedNeighbourhood,
            _ => Result.Success()
        };
    }

    private static class Errors
    {
        public static readonly Error UnsupportedCity = Error.Validation("Search.UnsupportedCity",
            $"Unsupported city. Choose one of: {string.Join(", ", Enum.GetNames<City>())}.");

        public static readonly Error NeighbourhoodNotAllowed = Error.Validation("Search.NeighbourhoodNotAllowed",
            "A neighbourhood can only be given when the city is London.");

        public static readonly Error NeighbourhoodRequired = Error.Validation("Search.NeighbourhoodRequired",
            "A neighbourhood is required when the city is London.");

        public static readonly Error UnsupportedNeighbourhood = Error.Validation("Search.UnsupportedNeighbourhood",
            "Unsupported London neighbourhood.");
    }
}
