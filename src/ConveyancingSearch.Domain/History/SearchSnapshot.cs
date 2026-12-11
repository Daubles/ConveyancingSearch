using ConveyancingSearch.Domain.Locations;

namespace ConveyancingSearch.Domain.History;

/// <summary>
/// The results one provider returned for one location in a given week. Only the first search of the week is stored.
/// </summary>
public class SearchSnapshot
{
    public long Id { get; init; }
    public required string Provider { get; init; }
    public City City { get; init; }
    public LondonNeighbourhood? Neighbourhood { get; init; }
    
    /// <summary>The Monday (UTC) of the week this snapshot belongs to.</summary>
    public DateOnly WeekStart { get; init; }
    public DateTimeOffset CapturedAt { get; init; }
    public List<SnapshotEntry> Entries { get; init; } = [];
}
