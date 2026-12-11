using System.Net;
using ConveyancingSearch.Api.FunctionalTests.Infrastructure;
using ConveyancingSearch.Application.Search;
using ConveyancingSearch.Domain.History;
using ConveyancingSearch.Domain.Locations;
using Microsoft.EntityFrameworkCore;

namespace ConveyancingSearch.Api.FunctionalTests.Endpoints;

[Collection(ApiCollection.Name)]
public class SearchEndpointTests(ConveyancingSearchApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task ACitySearch_ReturnsItsConveyancers()
    {
        var response = await _client.GetAsync("/api/search?cities=Leeds");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var result = await response.ReadAsAsync<ConveyancerSearchResultDto>();
        result.Conveyancers.Select(c => c.Name).ShouldBe(["Leeds Law", "Yorkshire Conveyancing"]);
        result.Conveyancers[0].ShouldBe(new ConveyancerSummaryDto("Leeds Law", "1 Park Row, Leeds", "01130000000",
            9, 120, false, City.Leeds, null, "Leeds"));
        result.FailedLocations.ShouldBeEmpty();
    }

    [Fact]
    public async Task WritesEnumsAsStrings()
    {
        var body = await _client.GetStringAsync("/api/search?cities=London&neighbourhoods=Soho");

        body.ShouldContain("\"city\":\"London\"");
        body.ShouldContain("\"neighbourhood\":\"Soho\"");
        body.ShouldContain("\"location\":\"Soho, London\"");
    }

    [Fact]
    public async Task AMultiLocationSearch_ReturnsEveryLocationInOrder()
    {
        var response = await _client.GetAsync("/api/search?cities=London&cities=Leeds&neighbourhoods=Soho");

        var result = await response.ReadAsAsync<ConveyancerSearchResultDto>();
        result.Conveyancers.Select(c => c.Location).ShouldBe(["Soho, London", "Leeds", "Leeds"]);
    }

    [Fact]
    public async Task WhenSomeLocationsFail_ReturnsTheRestAndListsTheFailures()
    {
        var response = await _client.GetAsync("/api/search?cities=Leeds&cities=Bristol");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var result = await response.ReadAsAsync<ConveyancerSearchResultDto>();
        result.Conveyancers.ShouldAllBe(c => c.City == City.Leeds);
        result.FailedLocations.ShouldBe([new SearchLocationDto(City.Bristol, null, "Bristol")]);
    }

    [Fact]
    public async Task WhenEveryLocationFails_Returns502WithTheErrorCode()
    {
        var response = await _client.GetAsync("/api/search?cities=Bristol");

        response.StatusCode.ShouldBe(HttpStatusCode.BadGateway);
        var problem = await response.ReadProblemAsync();
        problem.Extensions["code"]!.ToString().ShouldBe(SearchErrors.NoProviderAvailable.Code);
    }

    [Fact]
    public async Task FlagsBranchesNotSeenInEarlierWeeksAsNew()
    {
        var lastWeek = SnapshotWeek.StartOf(DateTimeOffset.UtcNow).AddDays(-7);
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.SearchSnapshots.Add(new SearchSnapshot
            {
                Provider = FakeConveyancerProvider.ProviderName,
                City = City.Manchester,
                WeekStart = lastWeek,
                CapturedAt = DateTimeOffset.UtcNow.AddDays(-7),
                Entries = [new SnapshotEntry { ConveyancerKey = "manchester-old", Name = "Established Firm" }]
            });
            await db.SaveChangesAsync();
        }

        var result = await (await _client.GetAsync("/api/search?cities=Manchester"))
            .ReadAsAsync<ConveyancerSearchResultDto>();

        result.Conveyancers.Select(c => (c.Name, c.IsNew)).ShouldBe([
            ("Established Firm", false),
            ("New Firm", true)
        ]);
    }

    [Fact]
    public async Task RecordsThisWeeksResults()
    {
        await _client.GetAsync("/api/search?cities=London&neighbourhoods=Soho");

        await using var db = await factory.CreateDbContextAsync();
        var snapshot = await db.SearchSnapshots.Include(s => s.Entries).SingleAsync(s =>
            s.Provider == FakeConveyancerProvider.ProviderName
            && s.City == City.London
            && s.Neighbourhood == LondonNeighbourhood.Soho);
        snapshot.WeekStart.ShouldBe(SnapshotWeek.StartOf(DateTimeOffset.UtcNow));
        snapshot.Entries.ShouldHaveSingleItem().ConveyancerKey.ShouldBe("soho-1");
    }
}
