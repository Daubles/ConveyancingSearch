using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using ConveyancingSearch.Models;
using ConveyancingSearch.Options;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Options;

namespace ConveyancingSearch.Services;

public interface IConveyancingSearchService
{
    public Task<List<ConveyancerSummaryDto>> SearchConveyancersAsync(City city, LondonNeighbourhood? neighbourhood = null, 
        CancellationToken ct = default);

    public SearchOptionsDto GetSearchOptions();
}

public partial class ConveyancingSearchService(
    IHttpClientFactory httpClientFactory,
    HybridCache cache,
    IOptions<SolicitorsSearchOptions> options,
    ILogger<ConveyancingSearchService> logger) : IConveyancingSearchService
{
    private readonly HybridCacheEntryOptions _cacheOptions = new()
    {
        Expiration = options.Value.CacheDuration,
        LocalCacheExpiration = options.Value.CacheDuration
    };
    
    private static readonly SearchOptionsDto SearchOptions = new(
        Cities: Enum.GetValues<City>()
            .Select(c => new SearchOptionDto(c.ToString(), c.ToString()))
            .ToList(),
        LondonNeighbourhoods: Enum.GetValues<LondonNeighbourhood>()
            .Select(n => new SearchOptionDto(n.ToString(), n.ToDisplayName()))
            .OrderBy(o => o.Label, StringComparer.OrdinalIgnoreCase)
            .ToList());

    public SearchOptionsDto GetSearchOptions() => SearchOptions;

    public async Task<List<ConveyancerSummaryDto>> SearchConveyancersAsync(City city, LondonNeighbourhood? neighbourhood = null, 
        CancellationToken ct = default)
    {
        var url = $"conveyancing+{GetUrlSegment(city, neighbourhood)}.html";
        
        return await cache.GetOrCreateAsync(
            $"solicitors-search:{url}",
            url,
            (u, token) => new ValueTask<List<ConveyancerSummaryDto>>(FetchConveyancersAsync(u, token)),
            _cacheOptions,
            cancellationToken: ct);
    }

    private async Task<List<ConveyancerSummaryDto>> FetchConveyancersAsync(string url, CancellationToken ct)
    {
        var client = httpClientFactory.CreateClient("SolicitorsSearch");

        string response;
        try
        {
            response = await client.GetStringAsync(url, ct);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Request to solicitors.com failed for {Url} (status {StatusCode})", url, ex.StatusCode);
            throw;
        }

        var conveyancers = new List<ConveyancerSummaryDto>();

        // Every search results page has a results section. Throw and log if this is missing as solictors.com has likely
        // changed their site layout
        var searchSectionStart = response.IndexOf("class=\"result-section\"", StringComparison.Ordinal);
        if (searchSectionStart < 0)
        {
            logger.LogError("Unexpected page from solicitors.com for {Url}: no result-section found.", url);
            throw new HttpRequestException($"solicitors.com returned an unexpected page for '{url}'.");
        }

        var searchSectionEnd = response.IndexOf("class=\"pad-mob\"", searchSectionStart, StringComparison.Ordinal);
        
        var searchSection = response[searchSectionStart..(searchSectionEnd < 0 ? response.Length : searchSectionEnd)];
        var resultItems = ResultSectionSplitRegex().Split(searchSection).Skip(1);

        foreach (var result in resultItems)
        {
            var name = FetchValue(NameRegex().Match(result), "name");
            if (name is null) continue;

            // The stars and review count share one html block
            var reviewsBlock = ReviewsBlockRegex().Match(result);
            var reviews = reviewsBlock.Success ? reviewsBlock.Groups["reviews"].Value : null;

            conveyancers.Add(new ConveyancerSummaryDto(
                Name: name,
                Address: FetchValue(AddressRegex().Match(result), "addr"),
                PhoneNumber: FetchValue(PhoneRegex().Match(result), "tel"),
                Rating: ParseRating(reviews),
                ReviewCount: ParseReviewCount(reviews)));
        }

        return conveyancers;
    }
    
    // solicitors.com has no results page for London as a whole, only for its neighbourhoods.
    private static string GetUrlSegment(City city, LondonNeighbourhood? neighbourhood)
    {
        if (!Enum.IsDefined(city))
            throw new ArgumentException($"Unsupported city. Choose one of: {string.Join(", ", Enum.GetNames<City>())}.");

        if (city != City.London)
        {
            return neighbourhood is null
                ? city.ToUrlSegment()
                : throw new ArgumentException("A neighbourhood can only be given when the city is London.");
        }

        return neighbourhood switch
        {
            null => throw new ArgumentException("A neighbourhood is required when the city is London."),
            { } n when !Enum.IsDefined(n) => throw new ArgumentException("Unsupported London neighbourhood."),
            { } n => n.ToUrlSegment()
        };
    }

    // Ratings are listed with individual 'star' and 'half-star' and therefore need to be counted rather than parsing an int
    private static int? ParseRating(string? reviews)
    {
        if (reviews is null) return null;

        var stars = StarRegex().Matches(reviews);
        if (stars.Count == 0) return null;

        return stars.Sum(star => star.Groups["kind"].Value switch
        {
            "full" => 2,
            "half" => 1,
            _ => 0
        });
    }

    private static int? ParseReviewCount(string? reviews)
    {
        if (reviews is null) return null;

        var value = FetchValue(ReviewCountRegex().Match(reviews), "count");
        return int.TryParse(value, NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var count)
            ? count
            : null;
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

    [GeneratedRegex("""<span class="rev-results">(?<reviews>.*?)</span>""", RegexOptions.Singleline)]
    private static partial Regex ReviewsBlockRegex();

    [GeneratedRegex(@"\((?<count>\d[\d,]*)\)")]
    private static partial Regex ReviewCountRegex();

    [GeneratedRegex("""<div class="star-(?<kind>full|half|none)\b""")]
    private static partial Regex StarRegex();

    [GeneratedRegex("<address>(?<addr>.*?)</address>", RegexOptions.Singleline)]
    private static partial Regex AddressRegex();
}