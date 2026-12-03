using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using ConveyancingSearch.Models;

namespace ConveyancingSearch.Services.Providers;

/// <summary>Scrapes conveyancer listings from solicitors.com search result pages.</summary>
public partial class SolicitorsWebsiteProvider(
    IHttpClientFactory httpClientFactory,
    ILogger<SolicitorsWebsiteProvider> logger) : IConveyancerProvider
{
    public const string HttpClientName = "SolicitorsSearch";

    public string Name => "solicitors.com";

    public async Task<IReadOnlyList<ConveyancerSummaryDto>> SearchAsync(ConveyancerSearchQuery query,
        CancellationToken ct)
    {
        var url = $"conveyancing+{GetUrlSegment(query)}.html";
        var client = httpClientFactory.CreateClient(HttpClientName);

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

        return ParseResults(response, url);
    }

    private List<ConveyancerSummaryDto> ParseResults(string response, string url)
    {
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
                PhoneNumber: ParsePhoneNumber(FetchValue(PhoneRegex().Match(result), "tel")),
                Rating: ParseRating(reviews),
                ReviewCount: ParseReviewCount(reviews)));
        }

        return conveyancers;
    }

    // solicitors.com has no results page for London as a whole, only for its neighbourhoods. The service validates
    // the query before it reaches here, so London always arrives with a neighbourhood.
    private static string GetUrlSegment(ConveyancerSearchQuery query) =>
        query.Neighbourhood is { } n ? n.ToUrlSegment() : query.City.ToUrlSegment();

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

    // tel: links can contain spaces, dashes or brackets (sometimes URL-encoded), so keep only a leading '+' and the digits
    private static string? ParsePhoneNumber(string? tel)
    {
        if (tel is null) return null;

        var decoded = Uri.UnescapeDataString(tel).Trim();
        var digits = new string(decoded.Where(char.IsAsciiDigit).ToArray());
        if (digits.Length == 0) return null;

        return decoded.StartsWith('+') ? "+" + digits : digits;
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

    [GeneratedRegex("""href="tel:(?<tel>[^"]+)""")]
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
