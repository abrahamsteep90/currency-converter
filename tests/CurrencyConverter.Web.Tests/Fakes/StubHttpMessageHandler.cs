using System.Net;

namespace CurrencyConverter.Web.Tests.Fakes;

/// <summary>Answers every request with a fixed response, or throws, and records what was requested.</summary>
internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpResponseMessage> _respond;

    private StubHttpMessageHandler(Func<HttpResponseMessage> respond) => _respond = respond;

    public List<Uri?> RequestedUris { get; } = [];

    public static StubHttpMessageHandler Returning(HttpStatusCode status, string json, string mediaType = "application/json") =>
        new(() => new HttpResponseMessage(status) { Content = new StringContent(json, System.Text.Encoding.UTF8, mediaType) });

    public static StubHttpMessageHandler Throwing(Exception exception) => new(() => throw exception);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestedUris.Add(request.RequestUri);
        return Task.FromResult(_respond());
    }
}
