namespace CurrencyConverter.Core.Rates;

/// <summary>Where exchange rates come from. The ECB implementation lives in Infrastructure.</summary>
public interface IExchangeRateProvider
{
    /// <summary>The latest rate table.</summary>
    Task<ExchangeRateTable> GetLatestAsync(CancellationToken cancellationToken);
}
