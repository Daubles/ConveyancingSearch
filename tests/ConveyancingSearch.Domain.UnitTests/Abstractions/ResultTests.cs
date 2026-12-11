using ConveyancingSearch.Domain.Abstractions;

namespace ConveyancingSearch.Domain.UnitTests.Abstractions;

public class ResultTests
{
    private static readonly Error SomeError = Error.Validation("Test.Invalid", "Something was invalid.");

    [Fact]
    public void Success_IsSuccessfulWithNoError()
    {
        var result = Result.Success();

        result.IsSuccess.ShouldBeTrue();
        result.IsFailure.ShouldBeFalse();
        result.Error.ShouldBe(Error.None);
    }

    [Fact]
    public void Failure_IsFailedWithTheGivenError()
    {
        var result = Result.Failure(SomeError);

        result.IsSuccess.ShouldBeFalse();
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(SomeError);
    }

    [Fact]
    public void Failure_WithNoError_Throws()
    {
        Should.Throw<InvalidOperationException>(() => Result.Failure(Error.None));
    }

    [Fact]
    public void ImplicitConversionFromError_IsAFailure()
    {
        Result result = SomeError;

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(SomeError);
    }

    [Fact]
    public void GenericSuccess_ExposesTheValue()
    {
        var result = Result.Success(42);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(42);
    }

    [Fact]
    public void GenericFailure_ReadingTheValue_ThrowsWithTheErrorCode()
    {
        var result = Result.Failure<int>(SomeError);

        var ex = Should.Throw<InvalidOperationException>(() => result.Value);
        ex.Message.ShouldContain(SomeError.Code);
    }

    [Fact]
    public void ImplicitConversionFromValue_IsASuccess()
    {
        Result<string> result = "hello";

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe("hello");
    }

    [Fact]
    public void ImplicitConversionFromNullValue_Throws()
    {
        string? value = null;

        Should.Throw<ArgumentNullException>(() =>
        {
            Result<string> _ = value;
        });
    }

    [Fact]
    public void GenericImplicitConversionFromError_IsAFailure()
    {
        Result<string> result = SomeError;

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(SomeError);
    }
}
