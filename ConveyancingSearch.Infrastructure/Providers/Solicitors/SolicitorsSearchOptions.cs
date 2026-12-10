using System.ComponentModel.DataAnnotations;

namespace ConveyancingSearch.Infrastructure.Providers.Solicitors;

public class SolicitorsSearchOptions
{
    public const string SectionName = "SolicitorsSearch";

    [Required, Url]
    public string BaseAddress { get; set; } = "https://www.solicitors.com/";
}
