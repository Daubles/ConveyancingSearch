namespace ConveyancingSearch.Application.Search;

public record SearchOptionDto(string Value, string Label);

/// <param name="MaxLocationsPerSearch">
/// How many locations (cities, counting London as each chosen neighbourhood) one search may cover.
/// </param>
public record SearchOptionsDto(
    IReadOnlyList<SearchOptionDto> Cities,
    IReadOnlyList<SearchOptionDto> LondonNeighbourhoods,
    int MaxLocationsPerSearch);
