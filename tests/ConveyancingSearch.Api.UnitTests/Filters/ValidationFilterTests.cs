using ConveyancingSearch.Api.Filters;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;

namespace ConveyancingSearch.Api.UnitTests.Filters;

public class ValidationFilterTests
{
    public record TestRequest(string Value);

    private static readonly object NextResult = new();

    private readonly IValidator<TestRequest> _validator = Substitute.For<IValidator<TestRequest>>();
    private readonly ValidationFilter<TestRequest> _filter = new();
    private bool _nextCalled;

    private ValueTask<object?> Next(EndpointFilterInvocationContext _)
    {
        _nextCalled = true;
        return ValueTask.FromResult<object?>(NextResult);
    }

    private DefaultHttpContext HttpContext(bool withValidator = true)
    {
        var services = new ServiceCollection();
        if (withValidator) services.AddSingleton(_validator);
        return new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
    }

    private static EndpointFilterInvocationContext Context(HttpContext httpContext, params object?[] arguments) =>
        new DefaultEndpointFilterInvocationContext(httpContext, arguments);

    [Fact]
    public async Task AValidRequest_CallsTheHandler()
    {
        _validator.ValidateAsync(Arg.Any<TestRequest>(), Arg.Any<CancellationToken>()).Returns(new ValidationResult());

        var result = await _filter.InvokeAsync(Context(HttpContext(), new TestRequest("ok")), Next);

        result.ShouldBeSameAs(NextResult);
        _nextCalled.ShouldBeTrue();
    }

    [Fact]
    public async Task AnInvalidRequest_ReturnsAValidationProblemWithoutCallingTheHandler()
    {
        _validator.ValidateAsync(Arg.Any<TestRequest>(), Arg.Any<CancellationToken>())
            .Returns(new ValidationResult([new ValidationFailure("Value", "Value is wrong.")]));

        var result = await _filter.InvokeAsync(Context(HttpContext(), new TestRequest("bad")), Next);

        var problem = result.ShouldBeOfType<ProblemHttpResult>();
        problem.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        problem.ProblemDetails.ShouldBeOfType<HttpValidationProblemDetails>()
            .Errors["Value"].ShouldBe(["Value is wrong."]);
        _nextCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task WhenBindingAlreadyFailed_ReturnsABadRequestWithoutValidating()
    {
        var httpContext = HttpContext();
        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        var result = await _filter.InvokeAsync(Context(httpContext, new TestRequest("default")), Next);

        result.ShouldBeOfType<ProblemHttpResult>().StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        await _validator.DidNotReceiveWithAnyArgs().ValidateAsync(default!, default);
        _nextCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task WhenTheRequestIsNotAnArgument_ReturnsABadRequest()
    {
        var result = await _filter.InvokeAsync(Context(HttpContext(), "something else"), Next);

        result.ShouldBeOfType<ProblemHttpResult>().StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        _nextCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task WhenNoValidatorIsRegistered_CallsTheHandler()
    {
        var result = await _filter.InvokeAsync(Context(HttpContext(withValidator: false), new TestRequest("ok")), Next);

        result.ShouldBeSameAs(NextResult);
    }
}
