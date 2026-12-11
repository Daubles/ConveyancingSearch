using NetArchTest.Rules;

namespace ConveyancingSearch.ArchitectureTests;

internal static class TestResultExtensions
{
    public static void ShouldBeSuccessful(this TestResult result) =>
        result.IsSuccessful.ShouldBeTrue(
            $"Offending types: {string.Join(", ", result.FailingTypeNames ?? [])}");
}
