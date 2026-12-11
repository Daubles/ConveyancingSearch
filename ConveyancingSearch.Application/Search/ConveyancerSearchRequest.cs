using ConveyancingSearch.Domain.Locations;

namespace ConveyancingSearch.Application.Search;

public record ConveyancerSearchRequest(City City, LondonNeighbourhood? Neighbourhood);
