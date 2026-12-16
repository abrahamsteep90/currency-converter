using System.Globalization;
using CurrencyConverter.Core.Conversion;
using CurrencyConverter.Core.Currencies;
using CurrencyConverter.Core.Rates;
using CurrencyConverter.Core.Tests.Fakes;

namespace CurrencyConverter.Core.Tests.Conversion;

public class CurrencyConversionServiceTests
{
    private static readonly DateOnly RateDate = new(2026, 12, 14);

    // ECB reference rates for 14 December 2026: units of each currency per 1 euro.
    private static readonly ExchangeRateTable EcbRates = new(RateDate, new Dictionary<CurrencyCode, decimal>
    {
        [Codes.Of("USD")] = 1.0754m,
        [Codes.Of("GBP")] = 0.83538m,
        [Codes.Of("JPY")] = 174.07m,
        [Codes.Of("IDR")] = 19806.18m,
    });

    // The worked examples in docs/design.md, section 5.
    [Theory]
    [InlineData("GBP", "USD", "100", "1.28732", "128.73")] // a cross rate through the euro
    [InlineData("GBP", "JPY", "100", "208.372", "20837")] // a currency with no minor units
    [InlineData("IDR", "GBP", "1000000", "0.0000421777", "42.18")] // why the rate uses significant figures
    public async Task Converts_the_worked_examples(string from, string to, string amount, string rate, string converted)
    {
        var result = await ConvertSuccessfully(new ConversionRequest(from, to, amount));

        Assert.Equal(from, result.From.Value);
        Assert.Equal(to, result.To.Value);
        Assert.Equal(rate, Text(result.Rate));
        Assert.Equal(converted, Text(result.ConvertedAmount));
        Assert.Equal(RateDate, result.RateDate);
    }

    [Fact]
    public async Task Rounds_an_exact_half_away_from_zero()
    {
        // 0.03 at a rate of 1.5 is exactly 0.045.
        var table = new ExchangeRateTable(RateDate, new Dictionary<CurrencyCode, decimal> { [Codes.Of("USD")] = 1.5m });

        var result = await ConvertSuccessfully(new ConversionRequest("EUR", "USD", "0.03"), table);

        Assert.Equal("0.05", Text(result.ConvertedAmount));
    }

    [Fact]
    public async Task Accepts_lower_case_codes()
    {
        var result = await ConvertSuccessfully(new ConversionRequest("gbp", "usd", "100"));

        Assert.Equal("GBP", result.From.Value);
        Assert.Equal("USD", result.To.Value);
    }

    [Fact]
    public async Task Shows_the_amount_with_every_minor_unit_of_its_currency()
    {
        var result = await ConvertSuccessfully(new ConversionRequest("GBP", "USD", "100"));

        Assert.Equal("100.00", Text(result.Amount));
    }

    [Fact]
    public async Task Converting_a_currency_to_itself_keeps_the_amount_at_a_rate_of_one()
    {
        var result = await ConvertSuccessfully(new ConversionRequest("GBP", "GBP", "12.34"));

        Assert.Equal(1m, result.Rate);
        Assert.Equal("12.34", Text(result.ConvertedAmount));
    }

    [Fact]
    public async Task Accepts_the_largest_amount()
    {
        await ConvertSuccessfully(new ConversionRequest("GBP", "USD", "1000000000000"));
    }

    [Fact]
    public async Task Accepts_trailing_zeros_beyond_the_minor_units()
    {
        // 100.0 JPY is a whole number of yen.
        await ConvertSuccessfully(new ConversionRequest("JPY", "GBP", "100.0"));
    }

    [Theory]
    [InlineData(null, "A currency code is required.")]
    [InlineData(" ", "A currency code is required.")]
    [InlineData("GB", "'GB' is not a three-letter currency code.")]
    [InlineData("CHF", "CHF is not a supported currency.")] // well-formed, but not in today's rates
    public async Task Reports_an_invalid_source_currency(string? from, string message)
    {
        var errors = await ConvertInvalid(new ConversionRequest(from, "USD", "100"));

        Assert.Equal(["from"], errors.Keys);
        Assert.Equal([message], errors["from"]);
    }

    [Fact]
    public async Task Reports_an_invalid_target_currency()
    {
        var errors = await ConvertInvalid(new ConversionRequest("GBP", "G1P", "100"));

        Assert.Equal(["to"], errors.Keys);
        Assert.Equal(["'G1P' is not a three-letter currency code."], errors["to"]);
    }

    [Fact]
    public async Task A_currency_in_the_rates_but_not_in_the_ISO_4217_table_is_not_supported()
    {
        // Without ISO 4217 data there is no name and no minor units to round to.
        var table = new ExchangeRateTable(RateDate, new Dictionary<CurrencyCode, decimal> { [Codes.Of("XYZ")] = 2m });

        var errors = await ConvertInvalid(new ConversionRequest("EUR", "XYZ", "100"), table);

        Assert.Equal(["XYZ is not a supported currency."], errors["to"]);
    }

    [Theory]
    [InlineData(null, "An amount is required.")]
    [InlineData("", "An amount is required.")]
    [InlineData("  ", "An amount is required.")]
    [InlineData("0", "The amount must be greater than 0.")]
    [InlineData("-5", "The amount must be greater than 0.")]
    [InlineData("1000000000000.01", "The amount must be at most 1,000,000,000,000.")]
    [InlineData("10.555", "GBP amounts can have at most 2 decimal places.")]
    public async Task Reports_an_invalid_amount(string? amount, string message)
    {
        var errors = await ConvertInvalid(new ConversionRequest("GBP", "USD", amount));

        Assert.Equal(["amount"], errors.Keys);
        Assert.Equal([message], errors["amount"]);
    }

    // Only digits, an optional minus sign and a decimal point. A comma is never a thousands separator:
    // "1,5" means 1.5 in much of Europe, so reading it as 15 would convert ten times the amount.
    [Theory]
    [InlineData("1,5")]
    [InlineData("1,000")]
    [InlineData("1e3")]
    [InlineData("abc")]
    [InlineData("12 34")]
    [InlineData("1.2.3")]
    [InlineData("99999999999999999999999999999999")] // too large for a decimal
    public async Task Reports_an_amount_that_is_not_a_plain_number(string amount)
    {
        var errors = await ConvertInvalid(new ConversionRequest("GBP", "USD", amount));

        Assert.Equal([$"'{amount}' is not a valid amount. Use digits and a decimal point, like 1234.56."], errors["amount"]);
    }

    [Fact]
    public async Task Ignores_spaces_around_the_amount()
    {
        var result = await ConvertSuccessfully(new ConversionRequest("GBP", "USD", " 100 "));

        Assert.Equal("100.00", Text(result.Amount));
    }

    [Fact]
    public async Task Reports_decimals_on_a_currency_without_minor_units()
    {
        var errors = await ConvertInvalid(new ConversionRequest("JPY", "GBP", "100.5"));

        Assert.Equal(["JPY amounts must be whole numbers."], errors["amount"]);
    }

    [Fact]
    public async Task Reports_every_problem_at_once()
    {
        var errors = await ConvertInvalid(new ConversionRequest("GB", "CHF", "-1"));

        Assert.Equal(["amount", "from", "to"], errors.Keys.Order());
    }

    [Fact]
    public async Task Lists_the_currencies_in_the_rates_sorted_by_code()
    {
        var currencies = await Service(EcbRates).GetCurrenciesAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["EUR", "GBP", "IDR", "JPY", "USD"], currencies.Select(currency => currency.Code.Value));
        Assert.Equal(new CurrencyInfo(Codes.Of("GBP"), "Pound sterling", 2), currencies[1]);
    }

    [Fact]
    public async Task Leaves_out_currencies_missing_from_the_ISO_4217_table()
    {
        var table = new ExchangeRateTable(RateDate, new Dictionary<CurrencyCode, decimal> { [Codes.Of("XYZ")] = 2m });

        var currencies = await Service(table).GetCurrenciesAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["EUR"], currencies.Select(currency => currency.Code.Value));
    }

    private static async Task<ConversionResult> ConvertSuccessfully(ConversionRequest request, ExchangeRateTable? table = null)
    {
        var outcome = await Convert(request, table);

        return Assert.IsType<ConversionOutcome.Success>(outcome).Result;
    }

    private static async Task<IReadOnlyDictionary<string, string[]>> ConvertInvalid(ConversionRequest request, ExchangeRateTable? table = null)
    {
        var outcome = await Convert(request, table);

        return Assert.IsType<ConversionOutcome.Invalid>(outcome).Errors;
    }

    private static Task<ConversionOutcome> Convert(ConversionRequest request, ExchangeRateTable? table) =>
        Service(table ?? EcbRates).ConvertAsync(request, TestContext.Current.CancellationToken);

    private static CurrencyConversionService Service(ExchangeRateTable table) => new(new FakeExchangeRateProvider(table));

    private static string Text(decimal value) => value.ToString(CultureInfo.InvariantCulture);
}
