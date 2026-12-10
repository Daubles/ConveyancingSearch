using System.ComponentModel.DataAnnotations;

namespace ConveyancingSearch.Application.Search;

public class ConveyancingSearchOptions
{
    public const string SectionName = "ConveyancingSearch";
    
    [Range(typeof(TimeSpan), "00:00:01", "7.00:00:00")]
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromHours(1);
}
