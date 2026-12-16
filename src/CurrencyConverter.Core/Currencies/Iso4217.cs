using System.Diagnostics.CodeAnalysis;

namespace CurrencyConverter.Core.Currencies;

/// <summary>Names and minor units for the currencies the ECB publishes, plus the euro.</summary>
public static class Iso4217
{
    public static bool TryGet(CurrencyCode code, [NotNullWhen(true)] out CurrencyInfo? info)
    {
        throw new NotImplementedException();
    }
}
