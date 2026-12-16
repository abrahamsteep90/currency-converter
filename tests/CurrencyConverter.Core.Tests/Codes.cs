using CurrencyConverter.Core.Currencies;

namespace CurrencyConverter.Core.Tests;

/// <summary>Builds currency codes for tests: Codes.Of("GBP").</summary>
internal static class Codes
{
    public static CurrencyCode Of(string text) => CurrencyCode.Parse(text);
}
