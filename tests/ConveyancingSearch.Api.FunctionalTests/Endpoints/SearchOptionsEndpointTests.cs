using System.Net;
using ConveyancingSearch.Api.FunctionalTests.Infrastructure;
using ConveyancingSearch.Application.Search;

namespace ConveyancingSearch.Api.FunctionalTests.Endpoints;

[Collection(ApiCollection.Name)]
public class SearchOptionsEndpointTests(ConveyancingSearchApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task ReturnsTheCitiesNeighbourhoodsAndLocationLimit()
    {
        var response = await _client.GetAsync("/api/search/options");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var options = await response.ReadAsAsync<SearchOptionsDto>();
        options.Cities.ShouldContain(new SearchOptionDto("Leeds", "Leeds"));
        options.LondonNeighbourhoods.ShouldContain(new SearchOptionDto("CamdenTown", "Camden Town"));
        options.MaxLocationsPerSearch.ShouldBe(10);
    }
}
