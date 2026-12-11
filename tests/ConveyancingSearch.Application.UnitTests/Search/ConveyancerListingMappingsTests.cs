using ConveyancingSearch.Application.Search;
using ConveyancingSearch.Domain;
using ConveyancingSearch.Domain.Locations;

namespace ConveyancingSearch.Application.UnitTests.Search;

public class ConveyancerListingMappingsTests
{
    [Fact]
    public void ListingToDto_CopiesTheListingAndLocation()
    {
        var listing = new ConveyancerListing("key", "Smith & Co", "1 High St", "0123", 9, 40);
        var location = new SearchLocation(City.London, LondonNeighbourhood.CamdenTown);

        var dto = listing.ToDto(location, isNew: true);

        dto.ShouldBe(new ConveyancerSummaryDto("Smith & Co", "1 High St", "0123", 9, 40, true,
            City.London, LondonNeighbourhood.CamdenTown, "Camden Town, London"));
    }

    [Fact]
    public void LocationToDto_UsesTheDisplayName()
    {
        var dto = new SearchLocation(City.Leeds).ToDto();

        dto.ShouldBe(new SearchLocationDto(City.Leeds, null, "Leeds"));
    }
}
