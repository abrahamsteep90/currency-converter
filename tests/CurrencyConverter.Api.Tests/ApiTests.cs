using System.Net;
using System.Text.Json;
using CurrencyConverter.Api.Tests.Fakes;
using CurrencyConverter.Core.Currencies;
using CurrencyConverter.Core.Rates;

namespace CurrencyConverter.Api.Tests;

public sealed class ApiTests : IAsyncDisposable
{
    // ECB reference rates for 14 December 2026: units of each currency per 1 euro.
    private static readonly ExchangeRateTable EcbRates = new(new DateOnly(2026, 12, 14), new Dictionary<CurrencyCode, decimal>
    {
        [CurrencyCode.Parse("USD")] = 1.0754m,
        [CurrencyCode.Parse("GBP")] = 0.83538m,
        [CurrencyCode.Parse("JPY")] = 174.07m,
    });

    private ApiFactory? _factory;

    [Fact]
    public async Task Currencies_are_listed_with_name_and_minor_units()
    {
        using var response = await Get("/api/v1/currencies");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await Json(response);
        var currencies = json.RootElement.EnumerateArray().ToList();
        Assert.Equal(["EUR", "GBP", "JPY", "USD"], currencies.Select(currency => currency.GetProperty("code").GetString()));
        Assert.Equal("Pound sterling", currencies[1].GetProperty("name").GetString());
        Assert.Equal(2, currencies[1].GetProperty("minorUnits").GetInt32());
    }

    [Fact]
    public async Task A_conversion_returns_the_documented_response()
    {
        using var response = await Get("/api/v1/convert?from=gbp&to=USD&amount=100");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await Json(response);
        var body = json.RootElement;
        Assert.Equal("GBP", body.GetProperty("from").GetString());
        Assert.Equal("USD", body.GetProperty("to").GetString());
        // Raw JSON text, so the decimal places are checked as well as the values.
        Assert.Equal("100.00", body.GetProperty("amount").GetRawText());
        Assert.Equal("128.73", body.GetProperty("convertedAmount").GetRawText());
        Assert.Equal("1.28732", body.GetProperty("rate").GetRawText());
        Assert.Equal("2026-12-14", body.GetProperty("rateDate").GetString());
        Assert.Equal("European Central Bank reference rates", body.GetProperty("source").GetString());
    }

    [Fact]
    public async Task Invalid_input_is_a_400_with_an_error_per_field()
    {
        using var response = await Get("/api/v1/convert?from=GB&to=CHF&amount=-1");

        using var json = await AssertProblem(response, HttpStatusCode.BadRequest);
        var errors = json.RootElement.GetProperty("errors");
        Assert.Equal(["amount", "from", "to"], errors.EnumerateObject().Select(field => field.Name).Order());
        Assert.Equal("'GB' is not a three-letter currency code.", errors.GetProperty("from")[0].GetString());
    }

    [Theory]
    [InlineData("abc", "abc")]
    [InlineData("1%2C5", "1,5")] // "1,5" must not be read as 15
    public async Task An_amount_that_is_not_a_plain_number_is_a_400_with_a_message(string query, string amount)
    {
        using var response = await Get($"/api/v1/convert?from=GBP&to=USD&amount={query}");

        using var json = await AssertProblem(response, HttpStatusCode.BadRequest);
        Assert.Equal(
            $"'{amount}' is not a valid amount. Use digits and a decimal point, like 1234.56.",
            json.RootElement.GetProperty("errors").GetProperty("amount")[0].GetString());
    }

    [Fact]
    public async Task No_rates_available_is_a_503()
    {
        using var response = await Get("/api/v1/convert?from=GBP&to=USD&amount=100", rates: null);

        (await AssertProblem(response, HttpStatusCode.ServiceUnavailable)).Dispose();
    }

    [Fact]
    public async Task The_health_check_answers_healthy()
    {
        using var response = await Get("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_OpenAPI_description_lists_the_endpoints()
    {
        using var response = await Get("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await Json(response);
        var paths = json.RootElement.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/api/v1/convert", out _));
        Assert.True(paths.TryGetProperty("/api/v1/currencies", out _));
    }

    [Fact]
    public async Task The_UI_is_served_from_the_root()
    {
        using var response = await Get("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<div id=\"app\">", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    // Without a Cache-Control header a browser may keep reusing an old index.html for a long time,
    // so after a deployment users would not see the new version until their cache expired.
    [Theory]
    [InlineData("/")]
    [InlineData("/some/page")]
    public async Task Browsers_always_check_for_a_newer_UI_page(string path)
    {
        using var response = await Get(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoCache, $"{path} should be sent with Cache-Control: no-cache.");
    }

    [Fact]
    public async Task An_unknown_API_route_is_a_404_not_the_UI()
    {
        using var response = await Get("/api/v1/unknown");

        (await AssertProblem(response, HttpStatusCode.NotFound)).Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }
    }

    private Task<HttpResponseMessage> Get(string url) => Get(url, EcbRates);

    private Task<HttpResponseMessage> Get(string url, ExchangeRateTable? rates)
    {
        _factory = new ApiFactory(new StubExchangeRateProvider(rates));
        var client = _factory.CreateClient();

        return client.GetAsync(new Uri(url, UriKind.Relative), TestContext.Current.CancellationToken);
    }

    // Checks a Problem Details response and returns its body, which can only be read once.
    private static async Task<JsonDocument> AssertProblem(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var json = await Json(response);
        Assert.Equal((int)status, json.RootElement.GetProperty("status").GetInt32());
        return json;
    }

    private static async Task<JsonDocument> Json(HttpResponseMessage response) =>
        await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken),
            cancellationToken: TestContext.Current.CancellationToken);
}
