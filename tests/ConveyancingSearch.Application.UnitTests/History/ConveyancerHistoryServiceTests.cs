using ConveyancingSearch.Application.Abstractions;
using ConveyancingSearch.Application.History;
using ConveyancingSearch.Domain.History;
using ConveyancingSearch.Domain.Locations;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using static ConveyancingSearch.Application.UnitTests.TestData.ListingFactory;

namespace ConveyancingSearch.Application.UnitTests.History;

public class ConveyancerHistoryServiceTests
{
    private const string Provider = "test-provider";
    private static readonly SearchLocation Location = new(City.London, LondonNeighbourhood.Soho);
    private static readonly DateOnly ThisWeek = new(2026, 12, 7);
    private static readonly DateOnly LastWeek = ThisWeek.AddDays(-7);
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private readonly ISearchHistoryRepository _repository = Substitute.For<ISearchHistoryRepository>();
    private readonly ConveyancerHistoryService _service;

    public ConveyancerHistoryServiceTests()
    {
        _repository.TryAddSnapshotAsync(Arg.Any<SearchSnapshot>(), Arg.Any<CancellationToken>()).Returns(true);
        _service = new ConveyancerHistoryService(_repository, new FakeTimeProvider(Now),
            NullLogger<ConveyancerHistoryService>.Instance);
    }

    private void GivenHistory(params ConveyancerWeeks[] history) =>
        _repository.GetLocationHistoryAsync(Provider, Location.City, Location.Neighbourhood, Arg.Any<CancellationToken>())
            .Returns(history);

    [Fact]
    public async Task WithNoHistory_RecordsASnapshotButFlagsNothingAsNew()
    {
        GivenHistory();

        var results = await _service.RecordAndAnnotateAsync(Provider, Location, ThisWeek,
            [Listing("a"), Listing("b")], CancellationToken.None);

        results.ShouldAllBe(r => !r.IsNew);
        await _repository.Received(1).TryAddSnapshotAsync(Arg.Any<SearchSnapshot>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task WithEarlierWeeks_FlagsOnlyBranchesNotSeenBefore()
    {
        GivenHistory(new ConveyancerWeeks("a", LastWeek, LastWeek));

        var results = await _service.RecordAndAnnotateAsync(Provider, Location, ThisWeek,
            [Listing("a"), Listing("b")], CancellationToken.None);

        results.Select(r => (r.Name, r.IsNew)).ShouldBe([("Firm a", false), ("Firm b", true)]);
    }

    [Fact]
    public async Task ABranchFirstSeenThisWeek_IsStillFlaggedAsNewOnLaterSearches()
    {
        // "b" was recorded by an earlier search this week, so it is in the history but not from before this week.
        GivenHistory(
            new ConveyancerWeeks("a", LastWeek, ThisWeek),
            new ConveyancerWeeks("b", ThisWeek, ThisWeek));

        var results = await _service.RecordAndAnnotateAsync(Provider, Location, ThisWeek,
            [Listing("a"), Listing("b")], CancellationToken.None);

        results.Single(r => r.Name == "Firm b").IsNew.ShouldBeTrue();
    }

    [Fact]
    public async Task WhenThisWeekIsAlreadyRecorded_DoesNotRecordAgain()
    {
        GivenHistory(new ConveyancerWeeks("a", LastWeek, ThisWeek));

        await _service.RecordAndAnnotateAsync(Provider, Location, ThisWeek, [Listing("a")], CancellationToken.None);

        await _repository.DidNotReceive().TryAddSnapshotAsync(Arg.Any<SearchSnapshot>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task WithNoResults_DoesNotRecordAnEmptySnapshot()
    {
        GivenHistory();

        var results = await _service.RecordAndAnnotateAsync(Provider, Location, ThisWeek, [], CancellationToken.None);

        results.ShouldBeEmpty();
        await _repository.DidNotReceive().TryAddSnapshotAsync(Arg.Any<SearchSnapshot>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecordsASnapshotOfTheResultsForTheLocationAndWeek()
    {
        GivenHistory();
        SearchSnapshot? saved = null;
        _repository.TryAddSnapshotAsync(Arg.Do<SearchSnapshot>(s => saved = s), Arg.Any<CancellationToken>())
            .Returns(true);
        var listing = Listing("a");

        await _service.RecordAndAnnotateAsync(Provider, Location, ThisWeek, [listing], CancellationToken.None);

        saved.ShouldNotBeNull();
        saved.Provider.ShouldBe(Provider);
        saved.City.ShouldBe(Location.City);
        saved.Neighbourhood.ShouldBe(Location.Neighbourhood);
        saved.WeekStart.ShouldBe(ThisWeek);
        saved.CapturedAt.ShouldBe(Now);
        var entry = saved.Entries.ShouldHaveSingleItem();
        entry.ConveyancerKey.ShouldBe(listing.Key);
        entry.Name.ShouldBe(listing.Name);
        entry.Address.ShouldBe(listing.Address);
        entry.PhoneNumber.ShouldBe(listing.PhoneNumber);
        entry.Rating.ShouldBe(listing.Rating);
        entry.ReviewCount.ShouldBe(listing.ReviewCount);
    }

    [Fact]
    public async Task ABranchListedTwice_IsRecordedOnceButReturnedAsListed()
    {
        GivenHistory();
        SearchSnapshot? saved = null;
        _repository.TryAddSnapshotAsync(Arg.Do<SearchSnapshot>(s => saved = s), Arg.Any<CancellationToken>())
            .Returns(true);

        var results = await _service.RecordAndAnnotateAsync(Provider, Location, ThisWeek,
            [Listing("a"), Listing("a")], CancellationToken.None);

        results.Count.ShouldBe(2);
        saved!.Entries.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task WhenAnotherRequestRecordedTheWeekFirst_StillReturnsTheResults()
    {
        GivenHistory();
        _repository.TryAddSnapshotAsync(Arg.Any<SearchSnapshot>(), Arg.Any<CancellationToken>()).Returns(false);

        var results = await _service.RecordAndAnnotateAsync(Provider, Location, ThisWeek,
            [Listing("a")], CancellationToken.None);

        results.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task ReturnedResults_CarryTheLocation()
    {
        GivenHistory();

        var results = await _service.RecordAndAnnotateAsync(Provider, Location, ThisWeek,
            [Listing("a")], CancellationToken.None);

        var result = results.ShouldHaveSingleItem();
        result.City.ShouldBe(City.London);
        result.Neighbourhood.ShouldBe(LondonNeighbourhood.Soho);
        result.Location.ShouldBe("Soho, London");
    }
}
