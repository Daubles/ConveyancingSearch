using ConveyancingSearch.Domain;
using ConveyancingSearch.Domain.Locations;
using Microsoft.AspNetCore.Mvc;

namespace ConveyancingSearch.Api.Contracts;

public record ConveyancerSearchRequest(
    [FromQuery(Name = "city")] City City,
    [FromQuery(Name = "neighbourhood")] LondonNeighbourhood? Neighbourhood = null)
{
    public ConveyancerSearchQuery ToQuery() => new(City, Neighbourhood);
}
