namespace CurrencyConverter.Core.Conversion;

/// <summary>The two rounding rules for a conversion. Exact halves always round away from zero.</summary>
public static class MoneyRounding
{
    /// <summary>The number of significant figures a quoted rate keeps.</summary>
    public const int RateSignificantFigures = 6;

    /// <summary>Rounds a rate to 6 significant figures: 1.2873183… becomes 1.28732, 0.0000421777445… becomes 0.0000421777.</summary>
    public static decimal QuoteRate(decimal rate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rate);

        // Decimal places to keep: 6 figures from the first significant digit.
        // 1.28… has its first digit at 10^0, so 5 places; 0.0000421… at 10^-5, so 10 places.
        // No ECB pair comes near 1,000,000 (the largest is about 24,000 IDR per GBP); such a rate
        // would need negative places, which Math.Round rejects with an ArgumentOutOfRangeException.
        var places = RateSignificantFigures - 1 - PowerOfTenOfFirstDigit(rate);

        return Math.Round(rate, places, MidpointRounding.AwayFromZero);
    }

    /// <summary>Rounds an amount to a currency's minor units, keeping all of them: 128.7 with 2 becomes 128.70.</summary>
    public static decimal ToMinorUnits(decimal amount, int minorUnits)
    {
        var rounded = Math.Round(amount, minorUnits, MidpointRounding.AwayFromZero);

        // A decimal remembers its decimal places, and adding a zero that has exactly
        // minorUnits places pads the result to that many: 128.7 + 0.00 = 128.70.
        var zeroWithMinorUnits = new decimal(0, 0, 0, isNegative: false, scale: (byte)minorUnits);
        return rounded + zeroWithMinorUnits;
    }

    // Exponent of the first significant digit: 3 for 1234.5, 0 for 1.28, -5 for 0.0000421. Value must be positive.
    private static int PowerOfTenOfFirstDigit(decimal value)
    {
        var power = 0;
        for (; value >= 10m; value /= 10m)
        {
            power++;
        }

        for (; value < 1m; value *= 10m)
        {
            power--;
        }

        return power;
    }
}
