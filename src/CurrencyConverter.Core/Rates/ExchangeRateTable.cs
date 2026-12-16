using System.Collections.Frozen;
using CurrencyConverter.Core.Currencies;

namespace CurrencyConverter.Core.Rates;

/// <summary>
/// One day's reference rates, each given as units of a currency per 1 euro (the ECB's format).
/// Any pair is derived through the euro.
/// </summary>
public sealed class ExchangeRateTable
{
    private static readonly CurrencyCode Euro =
        CurrencyCode.TryParse("EUR", out var euro) ? euro : throw new InvalidOperationException("EUR must parse.");

    private readonly FrozenDictionary<CurrencyCode, decimal> _unitsPerEuro;

    public ExchangeRateTable(DateOnly date, IReadOnlyDictionary<CurrencyCode, decimal> unitsPerEuro)
    {
        ArgumentNullException.ThrowIfNull(unitsPerEuro);

        var rates = new Dictionary<CurrencyCode, decimal> { [Euro] = 1m };
        foreach (var (code, rate) in unitsPerEuro)
        {
            if (code == Euro)
            {
                throw new ArgumentException("The euro is the base currency, so it cannot have a rate of its own.", nameof(unitsPerEuro));
            }

            if (rate <= 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(unitsPerEuro), rate, $"The rate for {code} must be greater than zero.");
            }

            rates[code] = rate;
        }

        Date = date;
        _unitsPerEuro = rates.ToFrozenDictionary();
    }

    /// <summary>The day the rates apply to.</summary>
    public DateOnly Date { get; }

    /// <summary>Every currency in the table, the euro included.</summary>
    public IReadOnlyCollection<CurrencyCode> Currencies => _unitsPerEuro.Keys;

    /// <summary>How many units of <paramref name="to"/> one unit of <paramref name="from"/> buys, unrounded.</summary>
    public bool TryGetRate(CurrencyCode from, CurrencyCode to, out decimal rate)
    {
        if (_unitsPerEuro.TryGetValue(from, out var fromPerEuro) && _unitsPerEuro.TryGetValue(to, out var toPerEuro))
        {
            // Both rates are "per euro", so dividing them cancels the euro out: (to/EUR) ÷ (from/EUR) = to/from.
            rate = toPerEuro / fromPerEuro;
            return true;
        }

        rate = 0m;
        return false;
    }
}
