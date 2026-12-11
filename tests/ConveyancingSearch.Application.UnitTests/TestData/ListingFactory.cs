using ConveyancingSearch.Domain;

namespace ConveyancingSearch.Application.UnitTests.TestData;

internal static class ListingFactory
{
    public static ConveyancerListing Listing(string key, string? name = null) =>
        new(key, name ?? $"Firm {key}", $"{key} High Street", "01234567890", 8, 12);
}
