namespace ConveyancingSearch.Models;

public enum City
{
    London,
    Birmingham,
    Leeds,
    Manchester,
    Sheffield,
    Bradford,
    Liverpool,
    Bristol
}

public static class CityExtensions
{
    public static string ToUrlSegment(this City city) => city.ToString().ToLowerInvariant();
}
