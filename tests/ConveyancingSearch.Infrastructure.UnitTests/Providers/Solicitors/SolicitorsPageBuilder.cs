using System.Text;

namespace ConveyancingSearch.Infrastructure.UnitTests.Providers.Solicitors;

/// <summary>Builds a page shaped like a solicitors.com search results page.</summary>
internal sealed class SolicitorsPageBuilder
{
    private readonly StringBuilder _items = new();

    public SolicitorsPageBuilder WithResult(string? name, string? address = null, string? tel = null,
        string? stars = null, string? reviewCount = null, string itemClass = "result-item")
    {
        _items.Append($"""<div class="{itemClass}">""");
        if (name is not null) _items.Append($"""<a href="/firm"><span class="h2">{name}</span></a>""");
        if (address is not null) _items.Append($"<address>{address}</address>");
        if (tel is not null) _items.Append($"""<a href="tel:{tel}">Call</a>""");
        if (stars is not null || reviewCount is not null)
        {
            _items.Append("""<span class="rev-results">""");
            foreach (var star in stars ?? "")
            {
                var kind = star switch { 'F' => "full", 'H' => "half", _ => "none" };
                _items.Append($"""<div class="star-{kind}"></div>""");
            }
            if (reviewCount is not null) _items.Append($"({reviewCount})");
            _items.Append("</span>");
        }
        _items.Append("</div>");
        return this;
    }

    public string Build() =>
        $"""
         <html><body>
         <div class="header">Not a result <span class="h2">Header heading</span></div>
         <section class="result-section">
         {_items}
         </section>
         <div class="pad-mob"><div class="result-item"><span class="h2">Footer advert</span></div></div>
         </body></html>
         """;
}
