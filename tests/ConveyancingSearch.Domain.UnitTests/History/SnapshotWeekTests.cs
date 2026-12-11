using ConveyancingSearch.Domain.History;

namespace ConveyancingSearch.Domain.UnitTests.History;

public class SnapshotWeekTests
{
    [Theory]
    [InlineData("2026-12-07T00:00:00Z", "2026-12-07")] // Monday, start of day
    [InlineData("2026-12-09T15:30:00Z", "2026-12-07")] // Wednesday
    [InlineData("2026-12-13T23:59:59Z", "2026-12-07")] // Sunday, end of day
    [InlineData("2026-12-14T00:00:00Z", "2026-12-14")] // next Monday
    [InlineData("2027-01-01T12:00:00Z", "2026-12-28")] // across a year boundary
    public void StartOf_ReturnsTheMondayOfTheWeek(string now, string expectedMonday)
    {
        var weekStart = SnapshotWeek.StartOf(DateTimeOffset.Parse(now));

        weekStart.ShouldBe(DateOnly.Parse(expectedMonday));
        weekStart.DayOfWeek.ShouldBe(DayOfWeek.Monday);
    }

    [Fact]
    public void StartOf_UsesUtcRatherThanTheOffsetsLocalDate()
    {
        // Monday 00:30 in UTC+2 is still Sunday in UTC, so it belongs to the previous week.
        var now = new DateTimeOffset(2026, 12, 14, 0, 30, 0, TimeSpan.FromHours(2));

        SnapshotWeek.StartOf(now).ShouldBe(new DateOnly(2026, 12, 7));
    }
}
