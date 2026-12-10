using ConveyancingSearch.Api.Extensions;
using ConveyancingSearch.Application.Search;
using ConveyancingSearch.Domain;
using ConveyancingSearch.Domain.Abstractions;

namespace ConveyancingSearch.Api.Endpoints;

public static class ConveyancingSearchEndpoints
{
    private const string EndpointGroup = "api/search";

    public static void MapConveyancingSearchEndpoints(this IEndpointRouteBuilder app)
    {
        var routeBuilder = app.MapGroup(EndpointGroup)
            .WithTags("Search");

        routeBuilder.MapGet("/options", (IConveyancingSearchService searchService) =>
                Results.Ok(searchService.GetSearchOptions()))
            .WithName("GetSearchOptions");

        routeBuilder.MapGet("/all", async ([AsParameters] ConveyancerSearchQuery query,
            IConveyancingSearchService searchService, CancellationToken ct = default) =>
        {
            var result = await searchService.SearchConveyancersAsync(query, ct);
            return result.Match(
                onSuccess: Results.Ok,
                onFailure: error => error.ToProblemDetails());
        })
        .WithName("SearchConveyancers");
    }
}