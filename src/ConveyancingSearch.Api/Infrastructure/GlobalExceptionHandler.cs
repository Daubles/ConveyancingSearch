using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ConveyancingSearch.Api.Infrastructure;

/// <summary>
/// Last-resort handler for exceptions nothing else caught. Expected failures (validation, an unavailable provider)
/// are returned as <c>Result</c> errors before they get here, so anything reaching this is a bug or an outage: it is
/// logged in full, but the client only gets a generic message and the trace id to quote.
/// </summary>
public class GlobalExceptionHandler(IProblemDetailsService problemDetailsService, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    // Non-standard, but widely used for "client closed the request"; nobody is waiting for the body anyway.
    private const int Status499ClientClosedRequest = 499;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        switch (exception)
        {
            case OperationCanceledException when httpContext.RequestAborted.IsCancellationRequested:
                logger.LogInformation("Request was cancelled by the client. TraceId: {TraceId}",
                    httpContext.TraceIdentifier);
                httpContext.Response.StatusCode = Status499ClientClosedRequest;
                return true;
            case BadHttpRequestException badRequest:
                logger.LogWarning(exception, "Bad request. TraceId: {TraceId}", httpContext.TraceIdentifier);
                return await WriteProblemAsync(httpContext, exception, badRequest.StatusCode,"The request was invalid.");
            default:
                logger.LogError(exception, "Unhandled exception occurred. TraceId: {TraceId}", httpContext.TraceIdentifier);
                return await WriteProblemAsync(httpContext, exception, StatusCodes.Status500InternalServerError,
                    "An unexpected error occurred. Please try again later.");
        }
    }
    
    private ValueTask<bool> WriteProblemAsync(HttpContext httpContext, Exception exception, int statusCode,
        string title)
    {
        httpContext.Response.StatusCode = statusCode;

        return problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title
            }
        });
    }
}
