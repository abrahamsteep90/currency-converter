namespace CurrencyConverter.Core.Conversion;

/// <summary>The two rounding rules for a conversion. Exact halves always round away from zero.</summary>
public static class MoneyRounding
{
    /// <summary>The number of significant figures a quoted rate keeps.</summary>
    public const int RateSignificantFigures = 6;

    /// <summary>Rounds a rate to 6 significant figures, without trailing zeros: 1.2873183… becomes 1.28732.</summary>
    public static decimal QuoteRate(decimal rate)
    {
        throw new NotImplementedException();
    }

    /// <summary>Rounds an amount to a currency's minor units, keeping all of them: 128.7 with 2 becomes 128.70.</summary>
    public static decimal ToMinorUnits(decimal amount, int minorUnits)
    {
        throw new NotImplementedException();
    }
}
