using ConveyancingSearch.Domain.Abstractions;

namespace ConveyancingSearch.Api.Extensions;

public static class ResultExtensions
{
    public static IResult ToProblemDetails(this Error error) =>
        Results.Problem(
            statusCode: GetStatusCode(error.Type),
            detail: error.Description,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });

    private static int GetStatusCode(ErrorType errorType) => errorType switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unavailable => StatusCodes.Status502BadGateway,
        _ => StatusCodes.Status500InternalServerError
    };
}
