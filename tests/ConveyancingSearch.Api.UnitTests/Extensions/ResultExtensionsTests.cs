using ConveyancingSearch.Api.Extensions;
using ConveyancingSearch.Domain.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ConveyancingSearch.Api.UnitTests.Extensions;

public class ResultExtensionsTests
{
    [Theory]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorType.Unavailable, StatusCodes.Status502BadGateway)]
    [InlineData(ErrorType.Failure, StatusCodes.Status500InternalServerError)]
    public void ToProblemDetails_MapsTheErrorTypeToAStatusCode(ErrorType type, int expectedStatus)
    {
        var result = new Error("Test.Code", "Description", type).ToProblemDetails();

        result.ShouldBeOfType<ProblemHttpResult>().StatusCode.ShouldBe(expectedStatus);
    }

    [Fact]
    public void ToProblemDetails_IncludesTheDescriptionAndCode()
    {
        var problem = Error.Unavailable("Search.Down", "Try later.").ToProblemDetails()
            .ShouldBeOfType<ProblemHttpResult>().ProblemDetails;

        problem.Detail.ShouldBe("Try later.");
        problem.Extensions["code"].ShouldBe("Search.Down");
    }
}
