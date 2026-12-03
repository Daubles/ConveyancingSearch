using Microsoft.AspNetCore.Mvc;

namespace ConveyancingSearch.Models;

public record ConveyancerSearchRequest(
    [FromQuery(Name = "city")] City City,
    [FromQuery(Name = "neighbourhood")] LondonNeighbourhood? Neighbourhood = null);
