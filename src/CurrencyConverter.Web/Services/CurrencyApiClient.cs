using CurrencyConverter.Contracts;

namespace CurrencyConverter.Web.Services;

public sealed class CurrencyApiClient(HttpClient http) : ICurrencyApiClient
{
    private readonly HttpClient _http = http;

    public Task<IReadOnlyList<CurrencyResponse>> GetCurrenciesAsync(CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<ConvertResult> ConvertAsync(string fromCurrency, string toCurrency, decimal? amount, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
