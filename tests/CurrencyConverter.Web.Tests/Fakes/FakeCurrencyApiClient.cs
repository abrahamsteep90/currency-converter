using CurrencyConverter.Contracts;
using CurrencyConverter.Web.Services;

namespace CurrencyConverter.Web.Tests.Fakes;

/// <summary>Answers with fixed data and remembers the last conversion it was asked for.</summary>
internal sealed class FakeCurrencyApiClient : ICurrencyApiClient
{
    public IReadOnlyList<CurrencyResponse>? Currencies { get; init; } =
    [
        new("EUR", "Euro", 2),
        new("GBP", "Pound sterling", 2),
        new("JPY", "Japanese yen", 0),
        new("USD", "US dollar", 2),
    ];

    public ConvertResult NextResult { get; set; } = new ConvertResult.Failed("No result was set up.");

    /// <summary>When set, a conversion waits for this reply instead of answering at once: a slow API.</summary>
    public TaskCompletionSource<ConvertResult>? PendingReply { get; set; }

    public (string From, string To, string? Amount)? LastRequest { get; private set; }

    public Task<IReadOnlyList<CurrencyResponse>> GetCurrenciesAsync(CancellationToken cancellationToken) =>
        Currencies is null
            ? throw new HttpRequestException("The API is unreachable.")
            : Task.FromResult(Currencies);

    public Task<ConvertResult> ConvertAsync(string fromCurrency, string toCurrency, string? amount, CancellationToken cancellationToken)
    {
        LastRequest = (fromCurrency, toCurrency, amount);
        return PendingReply?.Task ?? Task.FromResult(NextResult);
    }
}
