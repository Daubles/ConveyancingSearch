using ConveyancingSearch.Domain;
using ConveyancingSearch.Domain.Locations;

namespace ConveyancingSearch.Application.Search;

public record ConveyancerSummaryDto(
    string Name,
    string? Address,
    string? PhoneNumber,
    int? Rating,
    int? ReviewCount,
    bool IsNew,
    City City,
    LondonNeighbourhood? Neighbourhood,
    string Location);

/// <summary>A location in a search, as the client shows and re-submits it.</summary>
public record SearchLocationDto(City City, LondonNeighbourhood? Neighbourhood, string Location);

/// <param name="Conveyancers">Listings from every location that could be searched, in the order the locations were given.</param>
/// <param name="FailedLocations">Locations no provider could return results for; the rest of the search still succeeded.</param>
public record ConveyancerSearchResultDto(
    IReadOnlyList<ConveyancerSummaryDto> Conveyancers,
    IReadOnlyList<SearchLocationDto> FailedLocations);

public static class ConveyancerListingMappings
{
    public static ConveyancerSummaryDto ToDto(this ConveyancerListing listing, SearchLocation location, bool isNew) =>
        new(listing.Name, listing.Address, listing.PhoneNumber, listing.Rating, listing.ReviewCount, isNew,
            location.City, location.Neighbourhood, location.DisplayName);

    public static SearchLocationDto ToDto(this SearchLocation location) =>
        new(location.City, location.Neighbourhood, location.DisplayName);
}
