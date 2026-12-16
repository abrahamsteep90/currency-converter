using System.Globalization;
using CurrencyConverter.Core.Conversion;

namespace CurrencyConverter.Core.Tests.Conversion;

public class MoneyRoundingTests
{
    // Raw cross rates from the ECB rates of 14 December 2026; expected values worked out with Python's decimal module.
    [Theory]
    [InlineData("1.287318346141875553640259523", "1.28732")] // GBP -> USD
    [InlineData("208.3722377840024898848428260", "208.372")] // GBP -> JPY
    [InlineData("0.9298865538404314673609819602", "0.929887")] // USD -> EUR
    [InlineData("0.00004217774452216429417484845639", "0.0000421777")] // IDR -> GBP: small rates keep 6 figures
    [InlineData("19806.18", "19806.2")] // EUR -> IDR
    [InlineData("1234567.5", "1234570")] // large rates round to the left of the point
    [InlineData("1.234565", "1.23457")] // an exact half rounds away from zero
    [InlineData("1.0754", "1.0754")] // fewer than 6 figures: unchanged, no trailing zeros
    [InlineData("1", "1")]
    public void QuoteRate_keeps_six_significant_figures(string rate, string expected)
    {
        var quoted = MoneyRounding.QuoteRate(Dec(rate));

        Assert.Equal(expected, quoted.ToString(CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1.2")]
    public void QuoteRate_rejects_a_rate_that_is_not_positive(string rate)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MoneyRounding.QuoteRate(Dec(rate)));
    }

    [Theory]
    [InlineData("128.732", 2, "128.73")]
    [InlineData("42.1777", 2, "42.18")]
    [InlineData("20837.2", 0, "20837")]
    [InlineData("0.045", 2, "0.05")] // 0.03 at a rate of 1.5: banker's rounding would give 0.04
    [InlineData("2.5", 0, "3")] // banker's rounding would give 2
    [InlineData("128.7", 2, "128.70")] // always shows every minor unit
    [InlineData("100", 2, "100.00")]
    public void ToMinorUnits_rounds_half_away_from_zero_to_the_currency_decimals(string amount, int minorUnits, string expected)
    {
        var rounded = MoneyRounding.ToMinorUnits(Dec(amount), minorUnits);

        Assert.Equal(expected, rounded.ToString(CultureInfo.InvariantCulture));
    }

    private static decimal Dec(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);
}
