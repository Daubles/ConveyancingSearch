using ConveyancingSearch.Domain.Abstractions;

namespace ConveyancingSearch.Domain.UnitTests.Abstractions;

public class ErrorTests
{
    [Fact]
    public void Validation_CreatesAValidationError()
    {
        var error = Error.Validation("Code", "Description");

        error.ShouldBe(new Error("Code", "Description", ErrorType.Validation));
    }

    [Fact]
    public void Unavailable_CreatesAnUnavailableError()
    {
        var error = Error.Unavailable("Code", "Description");

        error.ShouldBe(new Error("Code", "Description", ErrorType.Unavailable));
    }

    [Fact]
    public void None_HasNoCodeOrDescription()
    {
        Error.None.Code.ShouldBeEmpty();
        Error.None.Description.ShouldBeEmpty();
    }
}
