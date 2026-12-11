namespace ConveyancingSearch.Domain;

/// <summary>A conveyancer branch as returned by a provider.</summary>
/// <param name="Key">
/// Identifies the branch across searches, so it can be compared with earlier weeks to tell whether it is new.
/// </param>
public record ConveyancerListing(
    string Key,
    string Name,
    string? Address,
    string? PhoneNumber,
    int? Rating,
    int? ReviewCount);
