using System.Net;
using System.Text.RegularExpressions;
using ConveyancingSearch.Models;

namespace ConveyancingSearch.Services;

public interface IConveyancingSearchService
{
    public Task<List<ConveyancerSummaryDto>> SearchConveyancersAsync(string city);
}

public partial class ConveyancingSearchService(IHttpClientFactory httpClientFactory) : IConveyancingSearchService
{
    public async Task<List<ConveyancerSummaryDto>> SearchConveyancersAsync(string city)
    {
        var client = httpClientFactory.CreateClient("SolicitorsSearch");
        
        var response = await client.GetStringAsync($"conveyancing+{city}.html");
        
        var searchSectionStart = response.IndexOf("class=\"result-section\"", StringComparison.Ordinal);
        var searchSectionEnd = response.IndexOf("class=\"pad-mob\"", searchSectionStart, StringComparison.Ordinal);
        
        var searchSection = response[searchSectionStart..(searchSectionEnd < 0 ? response.Length : searchSectionEnd)];
        var resultItems = ResultSectionSplitRegex().Split(searchSection).Skip(1);

        var conveyancers = new List<ConveyancerSummaryDto>();
        
        foreach (var result in resultItems)
        {
            var name = FetchValue(NameRegex().Match(result), "name");
            if (name is null) continue;

            conveyancers.Add(new ConveyancerSummaryDto(
                Name: name,
                Address: FetchValue(AddressRegex().Match(result), "addr"),
                PhoneNumber: FetchValue(PhoneRegex().Match(result), "tel")));
        }

        return conveyancers;
    }
    
    private static string? FetchValue(Match m, string name)
    {
        if (!m.Success) return null;
        var value = WebUtility.HtmlDecode(m.Groups[name].Value).Trim();
        return value.Length == 0 ? null : value;
    }
    
    [GeneratedRegex("""<div class="result-item[^"]*">""")]
    private static partial Regex ResultSectionSplitRegex();
    
    [GeneratedRegex("""<span class="h2">(?<name>[^<]+)""")]
    private static partial Regex NameRegex();
    
    [GeneratedRegex("""href="tel:(?<tel>\+?\d+)""")]
    private static partial Regex PhoneRegex();

    [GeneratedRegex("<address>(?<addr>.*?)</address>", RegexOptions.Singleline)]
    private static partial Regex AddressRegex();
}