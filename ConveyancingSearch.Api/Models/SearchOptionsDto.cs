namespace ConveyancingSearch.Models;

public record SearchOptionDto(string Value, string Label);

public record SearchOptionsDto(IReadOnlyList<SearchOptionDto> Cities, IReadOnlyList<SearchOptionDto> LondonNeighbourhoods);
