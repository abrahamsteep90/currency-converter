using System.Globalization;
using CurrencyConverter.Core.Currencies;
using CurrencyConverter.Core.Rates;

namespace CurrencyConverter.Core.Tests.Rates;

public class ExchangeRateTableTests
{
    // ECB reference rates for 14 December 2026: units of each currency per 1 euro.
    private static readonly DateOnly RateDate = new(2026, 12, 14);

    private static ExchangeRateTable Table() => new(RateDate, new Dictionary<CurrencyCode, decimal>
    {
        [Codes.Of("USD")] = 1.0754m,
        [Codes.Of("GBP")] = 0.83538m,
        [Codes.Of("JPY")] = 174.07m,
    });

    [Fact]
    public void Keeps_the_date_of_the_rates()
    {
        Assert.Equal(RateDate, Table().Date);
    }

    [Fact]
    public void Lists_every_currency_including_the_euro()
    {
        var codes = Table().Currencies.Select(code => code.Value).Order();

        Assert.Equal(["EUR", "GBP", "JPY", "USD"], codes);
    }

    [Fact]
    public void Euro_to_another_currency_is_the_published_rate()
    {
        Assert.Equal(1.0754m, Rate("EUR", "USD"));
    }

    [Fact]
    public void Another_currency_to_euro_is_the_inverse_of_the_published_rate()
    {
        Assert.Equal(0.9298865538m, Rate("USD", "EUR"), 10);
    }

    [Theory]
    [InlineData("GBP", "USD", "1.2873183461")] // 1.0754 / 0.83538
    [InlineData("GBP", "JPY", "208.3722377840")] // 174.07 / 0.83538
    public void A_cross_rate_goes_through_the_euro(string from, string to, string expected)
    {
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), Rate(from, to), 10);
    }

    [Theory]
    [InlineData("GBP")]
    [InlineData("EUR")]
    public void A_currency_to_itself_is_exactly_one(string code)
    {
        Assert.Equal(1m, Rate(code, code));
    }

    [Theory]
    [InlineData("CHF", "GBP")]
    [InlineData("GBP", "CHF")]
    [InlineData("CHF", "CHF")]
    public void TryGetRate_returns_false_when_a_currency_is_not_in_the_table(string from, string to)
    {
        Assert.False(Table().TryGetRate(Codes.Of(from), Codes.Of(to), out _));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1.5")]
    public void Rejects_a_rate_that_is_not_positive(string rate)
    {
        var rates = new Dictionary<CurrencyCode, decimal> { [Codes.Of("USD")] = decimal.Parse(rate, CultureInfo.InvariantCulture) };

        Assert.Throws<ArgumentOutOfRangeException>(() => new ExchangeRateTable(RateDate, rates));
    }

    [Fact]
    public void Rejects_a_rate_for_the_euro_itself()
    {
        var rates = new Dictionary<CurrencyCode, decimal> { [Codes.Of("EUR")] = 1m };

        Assert.Throws<ArgumentException>(() => new ExchangeRateTable(RateDate, rates));
    }

    private static decimal Rate(string from, string to)
    {
        Assert.True(Table().TryGetRate(Codes.Of(from), Codes.Of(to), out var rate), $"{from}->{to} should have a rate.");
        return rate;
    }
}
