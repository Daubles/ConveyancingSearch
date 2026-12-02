using ConveyancingSearch.Services;

namespace ConveyancingSearch.Endpoints;

public static class ConveyancingSearchEndpoints
{
    private const string EndpointGroup = "api/search";

    public static void MapConveyancingSearchEndpoints(this IEndpointRouteBuilder app)
    {
        var routeBuilder = app.MapGroup(EndpointGroup)
            .WithName("Search");

        routeBuilder.MapGet("/all", async (string city, IConveyancingSearchService searchService) =>
        {
            try
            {
                return Results.Ok(await searchService.SearchConveyancersAsync(city));
            }
            catch (HttpRequestException)
            {
                return Results.Problem(detail: "Solicitors.com is unavailable",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        });
    }
}