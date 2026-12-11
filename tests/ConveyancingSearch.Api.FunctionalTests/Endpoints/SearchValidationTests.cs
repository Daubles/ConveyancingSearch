using System.Net;
using ConveyancingSearch.Api.FunctionalTests.Infrastructure;

namespace ConveyancingSearch.Api.FunctionalTests.Endpoints;

[Collection(ApiCollection.Name)]
public class SearchValidationTests(ConveyancingSearchApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData("/api/search", "Cities")]
    [InlineData("/api/search?cities=99", "Cities[0]")]
    [InlineData("/api/search?cities=London", "Neighbourhoods")]
    [InlineData("/api/search?cities=Leeds&neighbourhoods=Soho", "Neighbourhoods")]
    [InlineData("/api/search?cities=London&neighbourhoods=Soho&neighbourhoods=Camden&neighbourhoods=Chelsea"
                + "&neighbourhoods=Bow&neighbourhoods=Lee&neighbourhoods=Kilburn&neighbourhoods=Fulham"
                + "&neighbourhoods=Putney&neighbourhoods=Penge&neighbourhoods=Acton&neighbourhoods=Ealing",
        "Locations")]
    public async Task AnInvalidSearch_ReturnsAValidationProblem(string url, string invalidField)
    {
        var response = await _client.GetAsync(url);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.ReadProblemAsync();
        problem.Errors.Keys.ShouldContain(invalidField);
    }

    [Theory]
    [InlineData("/api/search?cities=Atlantis")]
    [InlineData("/api/search?cities=London&neighbourhoods=Narnia")]
    public async Task AnUnrecognisedValue_ReturnsABadRequest(string url)
    {
        var response = await _client.GetAsync(url);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.ReadProblemAsync();
        problem.Title.ShouldBe("The request was invalid.");
    }
}
