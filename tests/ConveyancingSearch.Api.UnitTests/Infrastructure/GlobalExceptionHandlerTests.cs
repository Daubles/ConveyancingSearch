using ConveyancingSearch.Api.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace ConveyancingSearch.Api.UnitTests.Infrastructure;

public class GlobalExceptionHandlerTests
{
    private readonly IProblemDetailsService _problemDetails = Substitute.For<IProblemDetailsService>();
    private readonly GlobalExceptionHandler _handler;
    private ProblemDetailsContext? _written;

    public GlobalExceptionHandlerTests()
    {
        _problemDetails.TryWriteAsync(Arg.Do<ProblemDetailsContext>(c => _written = c)).Returns(true);
        _handler = new GlobalExceptionHandler(_problemDetails, NullLogger<GlobalExceptionHandler>.Instance);
    }

    [Fact]
    public async Task AnUnexpectedException_IsAGeneric500()
    {
        var httpContext = new DefaultHttpContext();
        var exception = new InvalidOperationException("secret internal detail");

        var handled = await _handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        handled.ShouldBeTrue();
        httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        _written.ShouldNotBeNull();
        _written.Exception.ShouldBeSameAs(exception);
        _written.ProblemDetails.Status.ShouldBe(StatusCodes.Status500InternalServerError);
        _written.ProblemDetails.Title.ShouldBe("An unexpected error occurred. Please try again later.");
        _written.ProblemDetails.Detail.ShouldBeNull();
    }

    [Fact]
    public async Task ABadHttpRequest_UsesItsStatusCode()
    {
        var httpContext = new DefaultHttpContext();

        await _handler.TryHandleAsync(httpContext,
            new BadHttpRequestException("too large", StatusCodes.Status413PayloadTooLarge), CancellationToken.None);

        httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status413PayloadTooLarge);
        _written!.ProblemDetails.Title.ShouldBe("The request was invalid.");
    }

    [Fact]
    public async Task ACancellationByTheClient_Returns499WithoutABody()
    {
        using var aborted = new CancellationTokenSource();
        await aborted.CancelAsync();
        var httpContext = new DefaultHttpContext { RequestAborted = aborted.Token };

        var handled = await _handler.TryHandleAsync(httpContext, new OperationCanceledException(),
            CancellationToken.None);

        handled.ShouldBeTrue();
        httpContext.Response.StatusCode.ShouldBe(499);
        await _problemDetails.DidNotReceiveWithAnyArgs().TryWriteAsync(default!);
    }

    [Fact]
    public async Task ACancellationNotCausedByTheClient_IsA500()
    {
        var httpContext = new DefaultHttpContext();

        await _handler.TryHandleAsync(httpContext, new TaskCanceledException("timed out"), CancellationToken.None);

        httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
    }
}
