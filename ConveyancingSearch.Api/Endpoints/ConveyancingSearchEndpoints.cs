using ConveyancingSearch.Models;
using ConveyancingSearch.Services;

namespace ConveyancingSearch.Endpoints;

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

        routeBuilder.MapGet("/all", async ([AsParameters] ConveyancerSearchRequest request,
            IConveyancingSearchService searchService, CancellationToken ct = default) =>
        {
            try
            {
                return Results.Ok(await searchService.SearchConveyancersAsync(request, ct));
            }
            catch (ArgumentException ex)
            {
                return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
            catch (HttpRequestException)
            {
                return Results.Problem(detail: "The search couldn't be completed. Please try again later.",
                    statusCode: StatusCodes.Status502BadGateway);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return Results.Empty;
            }
        })
        .WithName("SearchConveyancers");
    }
}