using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;

namespace CurrencyConverter.Core.Currencies;

/// <summary>Names and minor units for the currencies the ECB publishes, plus the euro.</summary>
public static class Iso4217
{
    // Names as the ECB writes them; minor units from ISO 4217.
    private static readonly FrozenDictionary<CurrencyCode, CurrencyInfo> Currencies = new[]
    {
        Currency("EUR", "Euro", 2),
        Currency("USD", "US dollar", 2),
        Currency("JPY", "Japanese yen", 0),
        Currency("CZK", "Czech koruna", 2),
        Currency("DKK", "Danish krone", 2),
        Currency("GBP", "Pound sterling", 2),
        Currency("HUF", "Hungarian forint", 2),
        Currency("PLN", "Polish zloty", 2),
        Currency("RON", "Romanian leu", 2),
        Currency("SEK", "Swedish krona", 2),
        Currency("CHF", "Swiss franc", 2),
        Currency("ISK", "Icelandic krona", 0),
        Currency("NOK", "Norwegian krone", 2),
        Currency("TRY", "Turkish lira", 2),
        Currency("AUD", "Australian dollar", 2),
        Currency("BRL", "Brazilian real", 2),
        Currency("CAD", "Canadian dollar", 2),
        Currency("CNY", "Chinese yuan renminbi", 2),
        Currency("HKD", "Hong Kong dollar", 2),
        Currency("IDR", "Indonesian rupiah", 2),
        Currency("ILS", "Israeli shekel", 2),
        Currency("INR", "Indian rupee", 2),
        Currency("KRW", "South Korean won", 0),
        Currency("MXN", "Mexican peso", 2),
        Currency("MYR", "Malaysian ringgit", 2),
        Currency("NZD", "New Zealand dollar", 2),
        Currency("PHP", "Philippine peso", 2),
        Currency("SGD", "Singapore dollar", 2),
        Currency("THB", "Thai baht", 2),
        Currency("ZAR", "South African rand", 2),
    }.ToFrozenDictionary(currency => currency.Code);

    public static bool TryGet(CurrencyCode code, [NotNullWhen(true)] out CurrencyInfo? info) =>
        Currencies.TryGetValue(code, out info);

    private static CurrencyInfo Currency(string code, string name, int minorUnits) =>
        CurrencyCode.TryParse(code, out var parsed)
            ? new CurrencyInfo(parsed, name, minorUnits)
            : throw new InvalidOperationException($"'{code}' in the ISO 4217 table is not a valid currency code.");
}
