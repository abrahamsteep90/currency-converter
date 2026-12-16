using CurrencyConverter.Core.Rates;

namespace CurrencyConverter.Core.Tests.Fakes;

/// <summary>Always returns the table it was given.</summary>
internal sealed class FakeExchangeRateProvider(ExchangeRateTable table) : IExchangeRateProvider
{
    public Task<ExchangeRateTable> GetLatestAsync(CancellationToken cancellationToken) => Task.FromResult(table);
}
