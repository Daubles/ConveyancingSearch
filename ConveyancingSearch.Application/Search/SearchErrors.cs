using ConveyancingSearch.Domain.Abstractions;

namespace ConveyancingSearch.Application.Search;

public static class SearchErrors
{
    public static readonly Error NoProviderAvailable = Error.Unavailable("Search.NoProviderAvailable",
        "The search couldn't be completed. Please try again later.");
}
