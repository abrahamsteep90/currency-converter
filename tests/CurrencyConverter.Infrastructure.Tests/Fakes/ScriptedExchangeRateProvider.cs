using CurrencyConverter.Core.Rates;

namespace CurrencyConverter.Infrastructure.Tests.Fakes;

/// <summary>Returns, or fails with, the next scripted result on each call, and counts the calls.</summary>
internal sealed class ScriptedExchangeRateProvider : IExchangeRateProvider
{
    private readonly Queue<Func<ExchangeRateTable>> _results = new();

    public int Calls { get; private set; }

    public ScriptedExchangeRateProvider ThenReturns(ExchangeRateTable table)
    {
        _results.Enqueue(() => table);
        return this;
    }

    public ScriptedExchangeRateProvider ThenFails()
    {
        _results.Enqueue(() => throw new ExchangeRatesUnavailableException("The source is down."));
        return this;
    }

    public Task<ExchangeRateTable> GetLatestAsync(CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult(_results.Dequeue()());
    }
}
