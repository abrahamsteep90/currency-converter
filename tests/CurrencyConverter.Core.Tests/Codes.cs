using CurrencyConverter.Core.Currencies;

namespace CurrencyConverter.Core.Tests;

/// <summary>Builds currency codes for tests: Codes.Of("GBP").</summary>
internal static class Codes
{
    public static CurrencyCode Of(string text) =>
        CurrencyCode.TryParse(text, out var code)
            ? code
            : throw new ArgumentException($"'{text}' is not a valid currency code.", nameof(text));
}
