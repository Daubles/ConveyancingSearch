namespace ConveyancingSearch.Domain.History;

public class SnapshotEntry
{
    public long Id { get; init; }

    public long SnapshotId { get; init; }

    public SearchSnapshot Snapshot { get; init; } = null!;

    public required string ConveyancerKey { get; init; }

    public required string Name { get; init; }

    public string? Address { get; init; }

    public string? PhoneNumber { get; init; }

    public int? Rating { get; init; }

    public int? ReviewCount { get; init; }
}
