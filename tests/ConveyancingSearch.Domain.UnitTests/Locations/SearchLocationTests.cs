using ConveyancingSearch.Domain.Locations;

namespace ConveyancingSearch.Domain.UnitTests.Locations;

public class SearchLocationTests
{
    [Fact]
    public void DisplayName_ForACity_IsTheCityName()
    {
        new SearchLocation(City.Leeds).DisplayName.ShouldBe("Leeds");
    }

    [Fact]
    public void DisplayName_ForANeighbourhood_IncludesTheNeighbourhoodAndCity()
    {
        new SearchLocation(City.London, LondonNeighbourhood.CamdenTown).DisplayName.ShouldBe("Camden Town, London");
    }

    [Fact]
    public void ToString_IsTheDisplayName()
    {
        var location = new SearchLocation(City.London, LondonNeighbourhood.Soho);

        location.ToString().ShouldBe(location.DisplayName);
    }

    [Fact]
    public void Locations_WithTheSameCityAndNeighbourhood_AreEqual()
    {
        new SearchLocation(City.London, LondonNeighbourhood.Soho)
            .ShouldBe(new SearchLocation(City.London, LondonNeighbourhood.Soho));
    }
}
