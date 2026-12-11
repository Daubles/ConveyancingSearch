using ConveyancingSearch.Application.Search;
using ConveyancingSearch.Domain.Locations;

namespace ConveyancingSearch.Application.UnitTests.Search;

public class ConveyancerSearchRequestTests
{
    [Fact]
    public void ToLocations_ForCitiesOtherThanLondon_ReturnsOneLocationPerCity()
    {
        var request = new ConveyancerSearchRequest([City.Leeds, City.Bristol], []);

        request.ToLocations().ShouldBe([new SearchLocation(City.Leeds), new SearchLocation(City.Bristol)]);
    }

    [Fact]
    public void ToLocations_ForLondon_ReturnsOneLocationPerNeighbourhood()
    {
        var request = new ConveyancerSearchRequest([City.London],
            [LondonNeighbourhood.Soho, LondonNeighbourhood.CamdenTown]);

        request.ToLocations().ShouldBe([
            new SearchLocation(City.London, LondonNeighbourhood.Soho),
            new SearchLocation(City.London, LondonNeighbourhood.CamdenTown)
        ]);
    }

    [Fact]
    public void ToLocations_KeepsTheOrderTheCitiesWereGiven()
    {
        var request = new ConveyancerSearchRequest([City.Leeds, City.London, City.Bristol],
            [LondonNeighbourhood.Soho]);

        request.ToLocations().ShouldBe([
            new SearchLocation(City.Leeds),
            new SearchLocation(City.London, LondonNeighbourhood.Soho),
            new SearchLocation(City.Bristol)
        ]);
    }

    [Fact]
    public void ToLocations_RemovesDuplicateCitiesAndNeighbourhoods()
    {
        var request = new ConveyancerSearchRequest([City.Leeds, City.Leeds, City.London, City.London],
            [LondonNeighbourhood.Soho, LondonNeighbourhood.Soho]);

        request.ToLocations().ShouldBe([
            new SearchLocation(City.Leeds),
            new SearchLocation(City.London, LondonNeighbourhood.Soho)
        ]);
    }

    [Fact]
    public void ToLocations_ForLondonWithNoNeighbourhoods_ReturnsNothingForLondon()
    {
        var request = new ConveyancerSearchRequest([City.London], []);

        request.ToLocations().ShouldBeEmpty();
    }
}
