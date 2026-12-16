using CurrencyConverter.Core.Rates;

namespace CurrencyConverter.Infrastructure.Ecb;

/// <summary>Reads the ECB's daily euro reference rates (one small XML file, published each working day).</summary>
public sealed class EcbExchangeRateProvider(HttpClient http) : IExchangeRateProvider
{
    public static readonly Uri DailyRatesUri = new("https://www.ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml");

    private readonly HttpClient _http = http;

    public Task<ExchangeRateTable> GetLatestAsync(CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
