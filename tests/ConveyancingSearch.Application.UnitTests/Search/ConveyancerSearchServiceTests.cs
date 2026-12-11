using ConveyancingSearch.Application.Abstractions;
using ConveyancingSearch.Application.Exceptions;
using ConveyancingSearch.Application.History;
using ConveyancingSearch.Application.Search;
using ConveyancingSearch.Domain;
using ConveyancingSearch.Domain.Locations;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute.ExceptionExtensions;
using static ConveyancingSearch.Application.UnitTests.TestData.ListingFactory;

namespace ConveyancingSearch.Application.UnitTests.Search;

public class ConveyancerSearchServiceTests : IDisposable
{
    private static readonly SearchLocation Leeds = new(City.Leeds);
    private static readonly SearchLocation Bristol = new(City.Bristol);

    private readonly ServiceProvider _cacheServices = new ServiceCollection().AddHybridCache().Services
        .BuildServiceProvider();
    private readonly IConveyancerHistoryService _history = Substitute.For<IConveyancerHistoryService>();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero));
    private readonly ConveyancingSearchOptions _options = new() { MaxLocationsPerSearch = 10, MaxConcurrentSearches = 4 };

    public ConveyancerSearchServiceTests()
    {
        // Mark everything that went through history as new, so tests can tell it apart from the fallback path.
        _history.RecordAndAnnotateAsync(Arg.Any<string>(), Arg.Any<SearchLocation>(), Arg.Any<DateOnly>(),
                Arg.Any<IReadOnlyList<ConveyancerListing>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.ArgAt<IReadOnlyList<ConveyancerListing>>(3)
                .Select(l => l.ToDto(call.ArgAt<SearchLocation>(1), isNew: true))
                .ToList());
    }

    public void Dispose() => _cacheServices.Dispose();

    private IConveyancingSearchService CreateService(params IConveyancerProvider[] providers) =>
        new ConveyancerSearchService(providers, _cacheServices.GetRequiredService<HybridCache>(), _history, _time, Options.Create(_options),
            NullLogger<ConveyancerSearchService>.Instance);

    private static IConveyancerProvider Provider(string name)
    {
        var provider = Substitute.For<IConveyancerProvider>();
        provider.Name.Returns(name);
        provider.SearchAsync(Arg.Any<SearchLocation>(), Arg.Any<CancellationToken>()).Returns([]);
        return provider;
    }

    private static ConveyancerSearchRequest Search(params City[] cities) => new(cities, []);

    [Fact]
    public async Task ReturnsTheResultsOfEveryLocationInTheOrderGiven()
    {
        var provider = Provider("p");
        provider.SearchAsync(Leeds, Arg.Any<CancellationToken>()).Returns([Listing("leeds-1"), Listing("leeds-2")]);
        provider.SearchAsync(Bristol, Arg.Any<CancellationToken>()).Returns([Listing("bristol-1")]);

        var result = await CreateService(provider).SearchConveyancersAsync(Search(City.Bristol, City.Leeds));

        result.IsSuccess.ShouldBeTrue();
        result.Value.Conveyancers.Select(c => c.Name).ShouldBe(["Firm bristol-1", "Firm leeds-1", "Firm leeds-2"]);
        result.Value.FailedLocations.ShouldBeEmpty();
    }

    [Fact]
    public async Task MergesTheResultsOfEveryProvider()
    {
        var first = Provider("first");
        first.SearchAsync(Leeds, Arg.Any<CancellationToken>()).Returns([Listing("a")]);
        var second = Provider("second");
        second.SearchAsync(Leeds, Arg.Any<CancellationToken>()).Returns([Listing("b")]);

        var result = await CreateService(first, second).SearchConveyancersAsync(Search(City.Leeds));

        result.Value.Conveyancers.Select(c => c.Name).ShouldBe(["Firm a", "Firm b"]);
    }

    [Fact]
    public async Task WhenOneProviderFails_ReturnsTheOtherProvidersResults()
    {
        var failing = Provider("failing");
        failing.SearchAsync(Leeds, Arg.Any<CancellationToken>()).ThrowsAsync(new ConveyancerProviderException("down"));
        var working = Provider("working");
        working.SearchAsync(Leeds, Arg.Any<CancellationToken>()).Returns([Listing("a")]);

        var result = await CreateService(failing, working).SearchConveyancersAsync(Search(City.Leeds));

        result.Value.Conveyancers.ShouldHaveSingleItem().Name.ShouldBe("Firm a");
        result.Value.FailedLocations.ShouldBeEmpty();
    }

    [Fact]
    public async Task WhenEveryProviderFailsForALocation_ListsItAsFailedAndReturnsTheRest()
    {
        var provider = Provider("p");
        provider.SearchAsync(Leeds, Arg.Any<CancellationToken>()).ThrowsAsync(new ConveyancerProviderException("down"));
        provider.SearchAsync(Bristol, Arg.Any<CancellationToken>()).Returns([Listing("a")]);

        var result = await CreateService(provider).SearchConveyancersAsync(Search(City.Leeds, City.Bristol));

        result.IsSuccess.ShouldBeTrue();
        result.Value.Conveyancers.ShouldHaveSingleItem().City.ShouldBe(City.Bristol);
        result.Value.FailedLocations.ShouldBe([new SearchLocationDto(City.Leeds, null, "Leeds")]);
    }

    [Fact]
    public async Task WhenEveryLocationFails_ReturnsNoProviderAvailable()
    {
        var provider = Provider("p");
        provider.SearchAsync(Arg.Any<SearchLocation>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ConveyancerProviderException("down"));

        var result = await CreateService(provider).SearchConveyancersAsync(Search(City.Leeds, City.Bristol));

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(SearchErrors.NoProviderAvailable);
    }

    [Fact]
    public async Task WhenAProviderTimesOut_TreatsItAsAFailure()
    {
        var provider = Provider("p");
        provider.SearchAsync(Leeds, Arg.Any<CancellationToken>()).ThrowsAsync(new TaskCanceledException("timeout"));

        var result = await CreateService(provider).SearchConveyancersAsync(Search(City.Leeds));

        result.Error.ShouldBe(SearchErrors.NoProviderAvailable);
    }

    [Fact]
    public async Task WhenTheCallerCancels_Throws()
    {
        var provider = Provider("p");
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() =>
            CreateService(provider).SearchConveyancersAsync(Search(City.Leeds), cts.Token));
    }

    [Fact]
    public async Task AnUnexpectedProviderException_IsNotSwallowed()
    {
        var provider = Provider("p");
        provider.SearchAsync(Leeds, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("bug"));

        await Should.ThrowAsync<InvalidOperationException>(() =>
            CreateService(provider).SearchConveyancersAsync(Search(City.Leeds)));
    }

    [Fact]
    public async Task AnnotatesResultsUsingTheHistoryForTheCurrentWeek()
    {
        var provider = Provider("p");
        provider.SearchAsync(Leeds, Arg.Any<CancellationToken>()).Returns([Listing("a")]);

        var result = await CreateService(provider).SearchConveyancersAsync(Search(City.Leeds));

        result.Value.Conveyancers.ShouldHaveSingleItem().IsNew.ShouldBeTrue();
        await _history.Received(1).RecordAndAnnotateAsync("p", Leeds, new DateOnly(2026, 12, 7),
            Arg.Any<IReadOnlyList<ConveyancerListing>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task WhenHistoryIsUnavailable_ReturnsTheResultsWithoutNewFlags()
    {
        var provider = Provider("p");
        provider.SearchAsync(Leeds, Arg.Any<CancellationToken>()).Returns([Listing("a")]);
        _history.RecordAndAnnotateAsync(Arg.Any<string>(), Arg.Any<SearchLocation>(), Arg.Any<DateOnly>(),
                Arg.Any<IReadOnlyList<ConveyancerListing>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new HistoryUnavailableException("db down"));

        var result = await CreateService(provider).SearchConveyancersAsync(Search(City.Leeds));

        var conveyancer = result.Value.Conveyancers.ShouldHaveSingleItem();
        conveyancer.Name.ShouldBe("Firm a");
        conveyancer.IsNew.ShouldBeFalse();
    }

    [Fact]
    public async Task RepeatSearchesInTheSameWeek_AreServedFromTheCache()
    {
        var provider = Provider("p");
        provider.SearchAsync(Leeds, Arg.Any<CancellationToken>()).Returns([Listing("a")]);
        var service = CreateService(provider);

        await service.SearchConveyancersAsync(Search(City.Leeds));
        var second = await service.SearchConveyancersAsync(Search(City.Leeds));

        second.Value.Conveyancers.ShouldHaveSingleItem().Name.ShouldBe("Firm a");
        await provider.Received(1).SearchAsync(Leeds, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ANewWeek_IsNotServedFromLastWeeksCache()
    {
        _options.CacheDuration = TimeSpan.FromDays(7);
        var provider = Provider("p");
        provider.SearchAsync(Leeds, Arg.Any<CancellationToken>()).Returns([Listing("a")]);
        var service = CreateService(provider);

        await service.SearchConveyancersAsync(Search(City.Leeds));
        _time.Advance(TimeSpan.FromDays(7));
        await service.SearchConveyancersAsync(Search(City.Leeds));

        await provider.Received(2).SearchAsync(Leeds, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FailedSearches_AreNotCached()
    {
        var provider = Provider("p");
        provider.SearchAsync(Leeds, Arg.Any<CancellationToken>())
            .Returns(
                _ => throw new ConveyancerProviderException("down"),
                _ => Task.FromResult<IReadOnlyList<ConveyancerListing>>([Listing("a")]));
        var service = CreateService(provider);

        var first = await service.SearchConveyancersAsync(Search(City.Leeds));
        var second = await service.SearchConveyancersAsync(Search(City.Leeds));

        first.IsFailure.ShouldBeTrue();
        second.Value.Conveyancers.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task RunsNoMoreLocationSearchesAtOnceThanConfigured()
    {
        _options.MaxConcurrentSearches = 2;
        var running = 0;
        var maxRunning = 0;
        var provider = Provider("p");
        provider.SearchAsync(Arg.Any<SearchLocation>(), Arg.Any<CancellationToken>()).Returns(async _ =>
        {
            var now = Interlocked.Increment(ref running);
            InterlockedMax(ref maxRunning, now);
            await Task.Delay(50);
            Interlocked.Decrement(ref running);
            return (IReadOnlyList<ConveyancerListing>)[Listing("a")];
        });

        await CreateService(provider).SearchConveyancersAsync(
            Search(City.Leeds, City.Bristol, City.Liverpool, City.Manchester, City.Sheffield, City.Bradford));

        maxRunning.ShouldBeLessThanOrEqualTo(2);
    }

    [Fact]
    public void GetSearchOptions_ListsEveryCityNeighbourhoodAndTheLocationLimit()
    {
        var options = CreateService().GetSearchOptions();

        options.Cities.Select(c => c.Value).ShouldBe(Enum.GetNames<City>());
        options.LondonNeighbourhoods.Count.ShouldBe(Enum.GetValues<LondonNeighbourhood>().Length);
        options.MaxLocationsPerSearch.ShouldBe(_options.MaxLocationsPerSearch);
    }

    [Fact]
    public void GetSearchOptions_LabelsNeighbourhoodsForDisplayAndSortsThemByLabel()
    {
        var neighbourhoods = CreateService().GetSearchOptions().LondonNeighbourhoods;

        neighbourhoods.ShouldContain(new SearchOptionDto("CamdenTown", "Camden Town"));
        neighbourhoods.Select(n => n.Label).ShouldBe(
            neighbourhoods.Select(n => n.Label).Order(StringComparer.OrdinalIgnoreCase));
    }

    private static void InterlockedMax(ref int target, int value)
    {
        int current;
        while ((current = Volatile.Read(ref target)) < value
               && Interlocked.CompareExchange(ref target, value, current) != current)
        {
        }
    }
}
