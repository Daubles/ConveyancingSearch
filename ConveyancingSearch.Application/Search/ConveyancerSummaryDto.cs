using ConveyancingSearch.Domain;

namespace ConveyancingSearch.Application.Search;

public record ConveyancerSummaryDto(
    string Name,
    string? Address,
    string? PhoneNumber,
    int? Rating,
    int? ReviewCount,
    bool IsNew);

public static class ConveyancerListingMappings
{
    public static ConveyancerSummaryDto ToDto(this ConveyancerListing listing, bool isNew) =>
        new(listing.Name, listing.Address, listing.PhoneNumber, listing.Rating, listing.ReviewCount, isNew);
}
