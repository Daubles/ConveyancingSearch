using FluentValidation;

namespace ConveyancingSearch.Api.Filters;

public class ValidationFilter<T> : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        // When a value can't be bound (missing, or e.g. an unknown city), minimal APIs set a 400 but still run filters,
        // with the failed parameter left at its default (City.London). Validating that would report errors about a
        // request the caller never made, and the handler would then return an empty 400, so stop here instead.
        if (context.HttpContext.Response.StatusCode == StatusCodes.Status400BadRequest)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "The request was invalid.",
                detail: "One or more values are missing or not recognised.");
        }

        var request = context.Arguments.OfType<T>().FirstOrDefault();

        if (request == null)
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "The request was invalid.");
        }

        var validator = context.HttpContext.RequestServices.GetService<IValidator<T>>();

        if (validator is not null)
        {
            var result = await validator.ValidateAsync(request, context.HttpContext.RequestAborted);
            if (!result.IsValid)
            {
                return Results.ValidationProblem(result.ToDictionary());
            }
        }

        return await next(context);
    }
}
