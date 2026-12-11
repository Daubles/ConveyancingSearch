using ConveyancingSearch.Domain.Locations;

namespace ConveyancingSearch.Domain.UnitTests.Locations;

public class LondonNeighbourhoodExtensionsTests
{
    [Theory]
    [InlineData(LondonNeighbourhood.Soho, "Soho")]
    [InlineData(LondonNeighbourhood.CamdenTown, "Camden Town")]
    [InlineData(LondonNeighbourhood.ElephantAndCastle, "Elephant And Castle")]
    [InlineData(LondonNeighbourhood.KingstonUponThames, "Kingston Upon Thames")]
    public void ToDisplayName_SplitsPascalCaseIntoWords(LondonNeighbourhood neighbourhood, string expected)
    {
        neighbourhood.ToDisplayName().ShouldBe(expected);
    }

    [Theory]
    [InlineData(LondonNeighbourhood.Soho, new[] { "Soho" })]
    [InlineData(LondonNeighbourhood.CamdenTown, new[] { "Camden", "Town" })]
    [InlineData(LondonNeighbourhood.HarrowOnTheHill, new[] { "Harrow", "On", "The", "Hill" })]
    public void ToWords_ReturnsEachWord(LondonNeighbourhood neighbourhood, string[] expected)
    {
        neighbourhood.ToWords().ShouldBe(expected);
    }

    [Fact]
    public void EveryNeighbourhood_HasADisplayNameWithoutLeadingOrDoubleSpaces()
    {
        foreach (var neighbourhood in Enum.GetValues<LondonNeighbourhood>())
        {
            var displayName = neighbourhood.ToDisplayName();

            displayName.ShouldNotStartWith(" ");
            displayName.ShouldNotContain("  ");
        }
    }
}
