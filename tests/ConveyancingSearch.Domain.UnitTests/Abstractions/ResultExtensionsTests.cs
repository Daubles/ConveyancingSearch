using ConveyancingSearch.Domain.Abstractions;

namespace ConveyancingSearch.Domain.UnitTests.Abstractions;

public class ResultExtensionsTests
{
    private static readonly Error SomeError = Error.Unavailable("Test.Unavailable", "Unavailable.");

    [Fact]
    public void Match_OnSuccess_CallsOnSuccess()
    {
        var outcome = Result.Success().Match(() => "success", e => e.Code);

        outcome.ShouldBe("success");
    }

    [Fact]
    public void Match_OnFailure_CallsOnFailureWithTheError()
    {
        var outcome = Result.Failure(SomeError).Match(() => "success", e => e.Code);

        outcome.ShouldBe(SomeError.Code);
    }

    [Fact]
    public void GenericMatch_OnSuccess_PassesTheValue()
    {
        var outcome = Result.Success(5).Match(v => v * 2, _ => -1);

        outcome.ShouldBe(10);
    }

    [Fact]
    public void GenericMatch_OnFailure_CallsOnFailureWithTheError()
    {
        var outcome = Result.Failure<int>(SomeError).Match(v => v.ToString(), e => e.Code);

        outcome.ShouldBe(SomeError.Code);
    }
}
