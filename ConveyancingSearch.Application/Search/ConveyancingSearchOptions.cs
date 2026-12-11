using System.ComponentModel.DataAnnotations;

namespace ConveyancingSearch.Application.Search;

public class ConveyancingSearchOptions
{
    public const string SectionName = "ConveyancingSearch";

    [Range(typeof(TimeSpan), "00:00:01", "7.00:00:00")]
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromHours(1);

    /// <summary>The most locations (cities, or London neighbourhoods) one search may cover.</summary>
    [Range(1, 100)]
    public int MaxLocationsPerSearch { get; set; } = 10;

    /// <summary>How many location searches one request runs at once, to avoid hammering the providers' sites.</summary>
    [Range(1, 16)]
    public int MaxConcurrentSearches { get; set; } = 4;
}
