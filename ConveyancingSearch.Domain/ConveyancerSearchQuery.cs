using ConveyancingSearch.Domain.Locations;

namespace ConveyancingSearch.Domain;

public record ConveyancerSearchQuery(City City, LondonNeighbourhood? Neighbourhood)
{
    /// <summary>
    /// Checks the location is one that can be searched: London needs a neighbourhood, other cities must not have one.
    /// </summary>
    /// <returns>A message describing the problem, or null if the query is valid.</returns>
    public string? Validate()
    {
        if (!Enum.IsDefined(City))
            return $"Unsupported city. Choose one of: {string.Join(", ", Enum.GetNames<City>())}.";

        if (City != City.London)
            return Neighbourhood is null ? null : "A neighbourhood can only be given when the city is London.";

        return Neighbourhood switch
        {
            null => "A neighbourhood is required when the city is London.",
            { } n when !Enum.IsDefined(n) => "Unsupported London neighbourhood.",
            _ => null
        };
    }
}
