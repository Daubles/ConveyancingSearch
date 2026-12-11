using System.Net;

namespace ConveyancingSearch.Infrastructure.UnitTests.TestDoubles;

/// <summary>Answers every request with the configured response (or exception) and records what was requested.</summary>
internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private Func<HttpRequestMessage, HttpResponseMessage> _respond = _ => new HttpResponseMessage(HttpStatusCode.OK);

    public List<Uri> RequestedUris { get; } = [];

    public void RespondWith(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        _respond = _ => new HttpResponseMessage(status) { Content = new StringContent(body) };

    public void Throw(Exception exception) => _respond = _ => throw exception;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        RequestedUris.Add(request.RequestUri!);
        return Task.FromResult(_respond(request));
    }
}
