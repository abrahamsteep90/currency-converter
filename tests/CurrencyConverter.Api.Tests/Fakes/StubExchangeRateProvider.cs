using CurrencyConverter.Core.Rates;

namespace CurrencyConverter.Api.Tests.Fakes;

/// <summary>Returns a fixed table, or always fails, in place of the ECB.</summary>
internal sealed class StubExchangeRateProvider(ExchangeRateTable? table) : IExchangeRateProvider
{
    public Task<ExchangeRateTable> GetLatestAsync(CancellationToken cancellationToken) =>
        table is null
            ? throw new ExchangeRatesUnavailableException("The ECB is down.")
            : Task.FromResult(table);
}
