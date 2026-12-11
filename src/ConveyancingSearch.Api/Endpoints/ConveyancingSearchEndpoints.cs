using ConveyancingSearch.Api.Extensions;
using ConveyancingSearch.Api.Filters;
using ConveyancingSearch.Application.Search;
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
            .Produces<SearchOptionsDto>()
            .WithName("GetSearchOptions");

        // e.g. GET /api/search?cities=Leeds&cities=London&neighbourhoods=Soho&neighbourhoods=CamdenTown
        routeBuilder.MapGet("", async ([AsParameters] ConveyancerSearchRequest request,
            IConveyancingSearchService searchService, CancellationToken ct) =>
        {
            var result = await searchService.SearchConveyancersAsync(request, ct);
            return result.Match(
                onSuccess: Results.Ok,
                onFailure: error => error.ToProblemDetails());
        })
        .AddEndpointFilter<ValidationFilter<ConveyancerSearchRequest>>()
        .Produces<ConveyancerSearchResultDto>()
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status502BadGateway)
        .WithName("SearchConveyancers");
    }
}