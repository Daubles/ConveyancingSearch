using System.ComponentModel.DataAnnotations;

namespace ConveyancingSearch.Options;

/// <summary>Settings for the solicitors.com integration, bound from the "SolicitorsSearch" config section.</summary>
public class SolicitorsSearchOptions
{
    public const string SectionName = "SolicitorsSearch";

    [Required, Url]
    public string BaseAddress { get; set; } = "https://www.solicitors.com/";

    /// <summary>How long search results are served from cache before solicitors.com is queried again.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "7.00:00:00")]
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromHours(1);
}
