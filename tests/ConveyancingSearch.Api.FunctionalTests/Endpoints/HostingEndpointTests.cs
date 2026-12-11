using System.Net;
using ConveyancingSearch.Api.FunctionalTests.Infrastructure;

namespace ConveyancingSearch.Api.FunctionalTests.Endpoints;

[Collection(ApiCollection.Name)]
public class HostingEndpointTests(ConveyancingSearchApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task HealthChecks_AreHealthy(string url)
    {
        var response = await _client.GetAsync(url);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldBe("Healthy");
    }

    [Fact]
    public async Task AnUnknownApiRoute_IsNotFound()
    {
        var response = await _client.GetAsync("/api/does-not-exist");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
