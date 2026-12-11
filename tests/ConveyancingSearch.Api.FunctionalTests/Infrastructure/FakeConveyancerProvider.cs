using ConveyancingSearch.Application.Abstractions;
using ConveyancingSearch.Application.Exceptions;
using ConveyancingSearch.Domain;
using ConveyancingSearch.Domain.Locations;

namespace ConveyancingSearch.Api.FunctionalTests.Infrastructure;

/// <summary>
/// Stands in for the real scraper with fixed results, so the tests don't depend on solicitors.com.
/// <see cref="City.Bristol"/> always fails; cities not listed here return no results.
/// </summary>
public class FakeConveyancerProvider : IConveyancerProvider
{
    public const string ProviderName = "fake";
    public const City FailingCity = City.Bristol;

    public static readonly IReadOnlyDictionary<SearchLocation, IReadOnlyList<ConveyancerListing>> Listings =
        new Dictionary<SearchLocation, IReadOnlyList<ConveyancerListing>>
        {
            [new SearchLocation(City.Leeds)] =
            [
                new("leeds-1", "Leeds Law", "1 Park Row, Leeds", "01130000000", 9, 120),
                new("leeds-2", "Yorkshire Conveyancing", null, null, null, null)
            ],
            [new SearchLocation(City.Manchester)] =
            [
                new("manchester-old", "Established Firm", "1 Deansgate", null, 8, 10),
                new("manchester-new", "New Firm", "2 Deansgate", null, 6, 2)
            ],
            [new SearchLocation(City.London, LondonNeighbourhood.Soho)] =
            [
                new("soho-1", "Soho Solicitors", "1 Dean Street", null, 10, 5)
            ]
        };

    public string Name => ProviderName;

    public Task<IReadOnlyList<ConveyancerListing>> SearchAsync(SearchLocation location, CancellationToken ct)
    {
        if (location.City == FailingCity)
            throw new ConveyancerProviderException($"{location} is unavailable.");

        return Task.FromResult(Listings.GetValueOrDefault(location) ?? []);
    }
}
