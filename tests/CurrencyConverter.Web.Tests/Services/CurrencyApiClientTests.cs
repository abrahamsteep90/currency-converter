using System.Net;
using CurrencyConverter.Web.Services;
using CurrencyConverter.Web.Tests.Fakes;

namespace CurrencyConverter.Web.Tests.Services;

public class CurrencyApiClientTests
{
    private const string Conversion = """
        {"from":"GBP","to":"USD","amount":100.00,"convertedAmount":128.73,"rate":1.28732,"rateDate":"2026-12-14","source":"European Central Bank reference rates"}
        """;

    [Fact]
    public async Task Gets_the_currency_list()
    {
        var handler = StubHttpMessageHandler.Returning(HttpStatusCode.OK, """[{"code":"GBP","name":"Pound sterling","minorUnits":2}]""");

        var currencies = await Client(handler).GetCurrenciesAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new Uri("https://converter.test/api/v1/currencies"), handler.RequestedUris.Single());
        Assert.Equal("Pound sterling", Assert.Single(currencies).Name);
    }

    [Fact]
    public async Task Sends_the_amount_in_invariant_format()
    {
        var handler = StubHttpMessageHandler.Returning(HttpStatusCode.OK, Conversion);

        await Client(handler).ConvertAsync("GBP", "USD", 1234.5m, TestContext.Current.CancellationToken);

        Assert.Equal(new Uri("https://converter.test/api/v1/convert?from=GBP&to=USD&amount=1234.5"), handler.RequestedUris.Single());
    }

    [Fact]
    public async Task Leaves_out_a_missing_amount_so_the_API_can_report_it()
    {
        var handler = StubHttpMessageHandler.Returning(HttpStatusCode.OK, Conversion);

        await Client(handler).ConvertAsync("GBP", "USD", null, TestContext.Current.CancellationToken);

        Assert.Equal(new Uri("https://converter.test/api/v1/convert?from=GBP&to=USD"), handler.RequestedUris.Single());
    }

    [Fact]
    public async Task A_200_is_a_conversion()
    {
        var result = await Convert(StubHttpMessageHandler.Returning(HttpStatusCode.OK, Conversion));

        var conversion = Assert.IsType<ConvertResult.Converted>(result).Conversion;
        Assert.Equal(128.73m, conversion.ConvertedAmount);
        Assert.Equal(new DateOnly(2026, 12, 14), conversion.RateDate);
    }

    [Fact]
    public async Task A_400_carries_the_errors_per_field()
    {
        var problem = """{"status":400,"errors":{"amount":["The amount must be greater than 0."]}}""";

        var result = await Convert(StubHttpMessageHandler.Returning(HttpStatusCode.BadRequest, problem, "application/problem+json"));

        var errors = Assert.IsType<ConvertResult.Rejected>(result).Errors;
        Assert.Equal(["The amount must be greater than 0."], errors["amount"]);
    }

    [Fact]
    public async Task A_503_says_the_rates_are_unavailable()
    {
        var result = await Convert(StubHttpMessageHandler.Returning(HttpStatusCode.ServiceUnavailable, """{"status":503}""", "application/problem+json"));

        Assert.Equal("Exchange rates are unavailable right now. Please try again later.", Assert.IsType<ConvertResult.Failed>(result).Message);
    }

    [Fact]
    public async Task Any_other_failure_says_the_conversion_failed()
    {
        var result = await Convert(StubHttpMessageHandler.Throwing(new HttpRequestException("Connection refused")));

        Assert.Equal("The conversion failed. Please try again.", Assert.IsType<ConvertResult.Failed>(result).Message);
    }

    private static Task<ConvertResult> Convert(StubHttpMessageHandler handler) =>
        Client(handler).ConvertAsync("GBP", "USD", 100m, TestContext.Current.CancellationToken);

    private static CurrencyApiClient Client(StubHttpMessageHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://converter.test/") });
}
