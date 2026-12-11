namespace ConveyancingSearch.Domain.History;

public static class SnapshotWeek
{
    /// <summary>The Monday (UTC) of the week containing <paramref name="now"/>.</summary>
    public static DateOnly StartOf(DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var daysSinceMonday = ((int)today.DayOfWeek + 6) % 7;
        return today.AddDays(-daysSinceMonday);
    }
}
