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

    // The API checks the amount, so the client sends exactly what was typed, safely escaped.
    [Theory]
    [InlineData("1234.5", "?from=GBP&to=USD&amount=1234.5")]
    [InlineData("1,5", "?from=GBP&to=USD&amount=1%2C5")]
    [InlineData("1e3", "?from=GBP&to=USD&amount=1e3")]
    [InlineData("10 & to=JPY", "?from=GBP&to=USD&amount=10%20%26%20to%3DJPY")]
    public async Task Sends_the_amount_exactly_as_typed(string amount, string expectedQuery)
    {
        var handler = StubHttpMessageHandler.Returning(HttpStatusCode.OK, Conversion);

        await Client(handler).ConvertAsync("GBP", "USD", amount, TestContext.Current.CancellationToken);

        Assert.Equal(expectedQuery, handler.RequestedUris.Single()!.Query);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Leaves_out_a_missing_amount_so_the_API_can_report_it(string? amount)
    {
        var handler = StubHttpMessageHandler.Returning(HttpStatusCode.OK, Conversion);

        await Client(handler).ConvertAsync("GBP", "USD", amount, TestContext.Current.CancellationToken);

        Assert.Equal("?from=GBP&to=USD", handler.RequestedUris.Single()!.Query);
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

    [Fact]
    public async Task A_timeout_says_the_conversion_failed()
    {
        var result = await Convert(StubHttpMessageHandler.Throwing(Timeout()));

        Assert.Equal("The conversion failed. Please try again.", Assert.IsType<ConvertResult.Failed>(result).Message);
    }

    [Fact]
    public async Task Cancelling_a_conversion_is_not_reported_as_a_failure()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var client = Client(StubHttpMessageHandler.Returning(HttpStatusCode.OK, Conversion));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.ConvertAsync("GBP", "USD", "100", cancelled.Token));
    }

    // The page treats HttpRequestException as "the list could not be loaded"; any other failure must arrive as one.
    [Fact]
    public async Task A_currency_list_that_times_out_is_reported_as_not_loaded()
    {
        var client = Client(StubHttpMessageHandler.Throwing(Timeout()));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetCurrenciesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_currency_list_that_is_not_JSON_is_reported_as_not_loaded()
    {
        var client = Client(StubHttpMessageHandler.Returning(HttpStatusCode.OK, "<html>Starting up</html>", "text/html"));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetCurrenciesAsync(TestContext.Current.CancellationToken));
    }

    // What HttpClient throws when its Timeout (100 seconds by default) runs out.
    private static TaskCanceledException Timeout() =>
        new("The request was canceled due to the configured HttpClient.Timeout elapsing.", new TimeoutException());

    private static Task<ConvertResult> Convert(StubHttpMessageHandler handler) =>
        Client(handler).ConvertAsync("GBP", "USD", "100", TestContext.Current.CancellationToken);

    private static CurrencyApiClient Client(StubHttpMessageHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://converter.test/") });
}
