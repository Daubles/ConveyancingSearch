using System.Net;
using ConveyancingSearch.Application.Exceptions;
using ConveyancingSearch.Domain.Locations;
using ConveyancingSearch.Infrastructure.Providers.Solicitors;
using ConveyancingSearch.Infrastructure.UnitTests.TestDoubles;
using Microsoft.Extensions.Logging.Abstractions;
using Polly.CircuitBreaker;

namespace ConveyancingSearch.Infrastructure.UnitTests.Providers.Solicitors;

public class SolicitorsWebsiteProviderTests
{
    private static readonly SearchLocation Leeds = new(City.Leeds);

    private readonly StubHttpMessageHandler _handler = new();
    private readonly SolicitorsWebsiteProvider _provider;

    public SolicitorsWebsiteProviderTests()
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(SolicitorsWebsiteProvider.HttpClientName)
            .Returns(_ => new HttpClient(_handler, disposeHandler: false)
            {
                BaseAddress = new Uri("https://solicitors.example/")
            });
        _provider = new SolicitorsWebsiteProvider(factory, NullLogger<SolicitorsWebsiteProvider>.Instance);
    }

    [Fact]
    public void Name_IsSolicitorsDotCom()
    {
        _provider.Name.ShouldBe("solicitors.com");
    }

    [Theory]
    [InlineData(City.Leeds, null, "https://solicitors.example/conveyancing+leeds.html")]
    [InlineData(City.London, LondonNeighbourhood.Soho, "https://solicitors.example/conveyancing+soho.html")]
    [InlineData(City.London, LondonNeighbourhood.CamdenTown, "https://solicitors.example/conveyancing+camden-town.html")]
    [InlineData(City.London, LondonNeighbourhood.HarrowOnTheHill,
        "https://solicitors.example/conveyancing+harrow-on-the-hill.html")]
    public async Task RequestsThePageForTheLocation(City city, LondonNeighbourhood? neighbourhood, string expectedUrl)
    {
        _handler.RespondWith(new SolicitorsPageBuilder().Build());

        await _provider.SearchAsync(new SearchLocation(city, neighbourhood), CancellationToken.None);

        _handler.RequestedUris.ShouldHaveSingleItem().ShouldBe(new Uri(expectedUrl));
    }

    [Fact]
    public async Task ParsesEveryFieldOfAListing()
    {
        _handler.RespondWith(new SolicitorsPageBuilder()
            .WithResult("Smith &amp; Co", address: " 1 High Street, Leeds LS1 1AA ", tel: "0113 496 0000",
                stars: "FFFFH", reviewCount: "1,234")
            .Build());

        var listing = (await _provider.SearchAsync(Leeds, CancellationToken.None)).ShouldHaveSingleItem();

        listing.Name.ShouldBe("Smith & Co");
        listing.Address.ShouldBe("1 High Street, Leeds LS1 1AA");
        listing.PhoneNumber.ShouldBe("01134960000");
        listing.Rating.ShouldBe(9);
        listing.ReviewCount.ShouldBe(1234);
    }

    [Fact]
    public async Task ReturnsEveryResultInPageOrder()
    {
        _handler.RespondWith(new SolicitorsPageBuilder()
            .WithResult("First")
            .WithResult("Second", itemClass: "result-item featured")
            .WithResult("Third")
            .Build());

        var listings = await _provider.SearchAsync(Leeds, CancellationToken.None);

        listings.Select(l => l.Name).ShouldBe(["First", "Second", "Third"]);
    }

    [Fact]
    public async Task IgnoresContentOutsideTheResultSection()
    {
        _handler.RespondWith(new SolicitorsPageBuilder().WithResult("Only result").Build());

        var listings = await _provider.SearchAsync(Leeds, CancellationToken.None);

        listings.ShouldHaveSingleItem().Name.ShouldBe("Only result");
    }

    [Fact]
    public async Task SkipsResultsWithoutAName()
    {
        _handler.RespondWith(new SolicitorsPageBuilder()
            .WithResult(null, address: "Somewhere")
            .WithResult("   ")
            .WithResult("Named")
            .Build());

        var listings = await _provider.SearchAsync(Leeds, CancellationToken.None);

        listings.ShouldHaveSingleItem().Name.ShouldBe("Named");
    }

    [Fact]
    public async Task OptionalFieldsThatAreMissing_AreNull()
    {
        _handler.RespondWith(new SolicitorsPageBuilder().WithResult("Bare Firm").Build());

        var listing = (await _provider.SearchAsync(Leeds, CancellationToken.None)).ShouldHaveSingleItem();

        listing.Address.ShouldBeNull();
        listing.PhoneNumber.ShouldBeNull();
        listing.Rating.ShouldBeNull();
        listing.ReviewCount.ShouldBeNull();
    }

    [Theory]
    [InlineData("FFFFF", 10)]
    [InlineData("FFFHN", 7)]
    [InlineData("NNNNN", 0)]
    [InlineData("H", 1)]
    public async Task CountsStarsIntoARatingOutOfTen(string stars, int expectedRating)
    {
        _handler.RespondWith(new SolicitorsPageBuilder().WithResult("Firm", stars: stars).Build());

        var listing = (await _provider.SearchAsync(Leeds, CancellationToken.None)).ShouldHaveSingleItem();

        listing.Rating.ShouldBe(expectedRating);
    }

    [Fact]
    public async Task AReviewCountWithoutStars_HasNoRating()
    {
        _handler.RespondWith(new SolicitorsPageBuilder().WithResult("Firm", reviewCount: "12").Build());

        var listing = (await _provider.SearchAsync(Leeds, CancellationToken.None)).ShouldHaveSingleItem();

        listing.Rating.ShouldBeNull();
        listing.ReviewCount.ShouldBe(12);
    }

    [Theory]
    [InlineData("+44 113 496 0000", "+441134960000")]
    [InlineData("%2B44%20(0)113-496-0000", "+4401134960000")]
    [InlineData("(0113) 496-0000", "01134960000")]
    [InlineData("call us", null)]
    public async Task NormalisesPhoneNumbersToDigits(string tel, string? expected)
    {
        _handler.RespondWith(new SolicitorsPageBuilder().WithResult("Firm", tel: tel).Build());

        var listing = (await _provider.SearchAsync(Leeds, CancellationToken.None)).ShouldHaveSingleItem();

        listing.PhoneNumber.ShouldBe(expected);
    }

    [Fact]
    public async Task Key_CombinesTheNormalisedNameAndAddress()
    {
        _handler.RespondWith(new SolicitorsPageBuilder()
            .WithResult("Smith &amp; Co.", address: "1 High St, Leeds")
            .Build());

        var listing = (await _provider.SearchAsync(Leeds, CancellationToken.None)).ShouldHaveSingleItem();

        listing.Key.ShouldBe("smith co|1 high st leeds");
    }

    [Fact]
    public async Task Key_IgnoresCosmeticDifferences()
    {
        _handler.RespondWith(new SolicitorsPageBuilder()
            .WithResult("Smith &amp; Co", address: "1 High St, Leeds")
            .WithResult("SMITH and CO", address: "1 High St, Leeds") // a different firm: words differ
            .WithResult("smith  &  co.", address: "1&nbsp;HIGH st.,  leeds")
            .Build());

        var keys = (await _provider.SearchAsync(Leeds, CancellationToken.None)).Select(l => l.Key).ToList();

        keys[0].ShouldBe(keys[2]);
        keys[0].ShouldNotBe(keys[1]);
    }

    [Fact]
    public async Task Key_TellsBranchesOfTheSameFirmApart()
    {
        _handler.RespondWith(new SolicitorsPageBuilder()
            .WithResult("Smith & Co", address: "1 High St")
            .WithResult("Smith & Co", address: "2 Low St")
            .WithResult("Smith & Co")
            .Build());

        var keys = (await _provider.SearchAsync(Leeds, CancellationToken.None)).Select(l => l.Key).ToList();

        keys.Distinct().Count().ShouldBe(3);
        keys[2].ShouldBe("smith co|");
    }

    [Fact]
    public async Task APageWithNoResults_ReturnsAnEmptyList()
    {
        _handler.RespondWith(new SolicitorsPageBuilder().Build());

        var listings = await _provider.SearchAsync(Leeds, CancellationToken.None);

        listings.ShouldBeEmpty();
    }

    [Fact]
    public async Task APageWithoutAResultSection_Throws()
    {
        _handler.RespondWith("<html><body>We've redesigned our site!</body></html>");

        var ex = await Should.ThrowAsync<ConveyancerProviderException>(() =>
            _provider.SearchAsync(Leeds, CancellationToken.None));

        ex.Message.ShouldContain("unexpected page");
    }

    [Fact]
    public async Task AnErrorStatusCode_ThrowsAProviderException()
    {
        _handler.RespondWith("Server error", HttpStatusCode.InternalServerError);

        var ex = await Should.ThrowAsync<ConveyancerProviderException>(() =>
            _provider.SearchAsync(Leeds, CancellationToken.None));

        ex.InnerException.ShouldBeOfType<HttpRequestException>();
    }

    [Fact]
    public async Task AnOpenCircuitBreaker_ThrowsAProviderException()
    {
        _handler.Throw(new BrokenCircuitException("open"));

        var ex = await Should.ThrowAsync<ConveyancerProviderException>(() =>
            _provider.SearchAsync(Leeds, CancellationToken.None));

        ex.InnerException.ShouldBeOfType<BrokenCircuitException>();
    }

    [Fact]
    public async Task Cancellation_IsNotWrapped()
    {
        _handler.Throw(new TaskCanceledException());

        await Should.ThrowAsync<TaskCanceledException>(() => _provider.SearchAsync(Leeds, CancellationToken.None));
    }
}
