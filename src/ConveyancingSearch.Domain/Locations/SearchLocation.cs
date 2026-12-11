namespace ConveyancingSearch.Domain.Locations;

/// <summary>
/// One place a provider is searched: a city, or for London (which has no city-wide results) one of its neighbourhoods.
/// </summary>
public record SearchLocation(City City, LondonNeighbourhood? Neighbourhood = null)
{
    /// <summary>e.g. "Leeds", or "Camden Town, London".</summary>
    public string DisplayName => Neighbourhood is { } n ? $"{n.ToDisplayName()}, {City}" : City.ToString();

    public override string ToString() => DisplayName;
}
