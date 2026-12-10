using ConveyancingSearch.Domain.Abstractions;
using ConveyancingSearch.Domain.Locations;

namespace ConveyancingSearch.Application.Search;

public static class SearchErrors
{
    public static readonly Error UnsupportedCity = Error.Validation("Search.UnsupportedCity",
        $"Unsupported city. Choose one of: {string.Join(", ", Enum.GetNames<City>())}.");

    public static readonly Error NeighbourhoodNotAllowed = Error.Validation("Search.NeighbourhoodNotAllowed",
        "A neighbourhood can only be given when the city is London.");

    public static readonly Error NeighbourhoodRequired = Error.Validation("Search.NeighbourhoodRequired",
        "A neighbourhood is required when the city is London.");

    public static readonly Error UnsupportedNeighbourhood = Error.Validation("Search.UnsupportedNeighbourhood",
        "Unsupported London neighbourhood.");

    public static readonly Error NoProviderAvailable = Error.Unavailable("Search.NoProviderAvailable",
        "The search couldn't be completed. Please try again later.");
}
