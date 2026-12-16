using CurrencyConverter.Core.Currencies;

namespace CurrencyConverter.Core.Rates;

/// <summary>
/// One day's reference rates, each given as units of a currency per 1 euro (the ECB's format).
/// Any pair is derived through the euro.
/// </summary>
public sealed class ExchangeRateTable
{
    public ExchangeRateTable(DateOnly date, IReadOnlyDictionary<CurrencyCode, decimal> unitsPerEuro)
    {
        throw new NotImplementedException();
    }

    /// <summary>The day the rates apply to.</summary>
    public DateOnly Date { get; }

    /// <summary>Every currency in the table, the euro included.</summary>
    public IReadOnlyCollection<CurrencyCode> Currencies { get; } = [];

    /// <summary>How many units of <paramref name="to"/> one unit of <paramref name="from"/> buys, unrounded.</summary>
    public bool TryGetRate(CurrencyCode from, CurrencyCode to, out decimal rate)
    {
        throw new NotImplementedException();
    }
}
