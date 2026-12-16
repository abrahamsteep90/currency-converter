using System.Net;
using CurrencyConverter.Core.Currencies;
using CurrencyConverter.Core.Rates;
using CurrencyConverter.Infrastructure.Ecb;
using CurrencyConverter.Infrastructure.Tests.Fakes;

namespace CurrencyConverter.Infrastructure.Tests.Ecb;

public class EcbExchangeRateProviderTests
{
    // A real response, saved on 16 December 2026: the rates for 15 December.
    private static readonly string SavedDailyFile = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "eurofxref-daily.xml"));

    [Fact]
    public async Task Reads_the_date_of_the_rates()
    {
        var table = await GetLatest(StubHttpMessageHandler.Returning(SavedDailyFile));

        Assert.Equal(new DateOnly(2026, 12, 15), table.Date);
    }

    [Fact]
    public async Task Reads_every_currency_plus_the_euro()
    {
        var table = await GetLatest(StubHttpMessageHandler.Returning(SavedDailyFile));

        Assert.Equal(30, table.Currencies.Count);
    }

    [Theory]
    [InlineData("USD", "1.0733")]
    [InlineData("JPY", "173.92")]
    [InlineData("IDR", "19765.89")]
    public async Task Reads_each_rate_exactly(string currency, string unitsPerEuro)
    {
        var table = await GetLatest(StubHttpMessageHandler.Returning(SavedDailyFile));

        Assert.True(table.TryGetRate(CurrencyCode.Parse("EUR"), CurrencyCode.Parse(currency), out var rate));
        Assert.Equal(decimal.Parse(unitsPerEuro, System.Globalization.CultureInfo.InvariantCulture), rate);
    }

    [Fact]
    public async Task Requests_the_ECB_daily_file()
    {
        var handler = StubHttpMessageHandler.Returning(SavedDailyFile);

        await GetLatest(handler);

        Assert.Equal([new Uri("https://www.ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml")], handler.RequestedUris);
    }

    [Fact]
    public async Task An_HTTP_error_means_rates_are_unavailable()
    {
        await AssertUnavailable(StubHttpMessageHandler.Returning("Service Unavailable", HttpStatusCode.ServiceUnavailable));
    }

    [Fact]
    public async Task A_network_failure_means_rates_are_unavailable()
    {
        await AssertUnavailable(StubHttpMessageHandler.Throwing(new HttpRequestException("Connection refused")));
    }

    public static TheoryData<string> UnreadableFiles =>
    [
        "<html><body>Maintenance</body></html>", // not the ECB format
        "<Envelope", // not XML at all
        Envelope("<Cube><Cube currency='USD' rate='1.0733'/></Cube>"), // no date
        Envelope("<Cube time='2026-12-15'></Cube>"), // a date but no rates
        Envelope("<Cube time='15/12/2026'><Cube currency='USD' rate='1.0733'/></Cube>"), // a date in the wrong format
        Envelope("<Cube time='2026-12-15'><Cube currency='USD' rate='abc'/></Cube>"), // a rate that is not a number
        Envelope("<Cube time='2026-12-15'><Cube currency='USD' rate='0'/></Cube>"), // a rate of zero
        Envelope("<Cube time='2026-12-15'><Cube currency='US1' rate='1.0733'/></Cube>"), // a code that is not three letters
    ];

    [Theory]
    [MemberData(nameof(UnreadableFiles))]
    public async Task An_unreadable_file_means_rates_are_unavailable(string body)
    {
        await AssertUnavailable(StubHttpMessageHandler.Returning(body));
    }

    private static async Task AssertUnavailable(StubHttpMessageHandler handler)
    {
        await Assert.ThrowsAsync<ExchangeRatesUnavailableException>(() => GetLatest(handler));
    }

    private static Task<ExchangeRateTable> GetLatest(StubHttpMessageHandler handler)
    {
        var provider = new EcbExchangeRateProvider(new HttpClient(handler));

        return provider.GetLatestAsync(TestContext.Current.CancellationToken);
    }

    // The ECB's envelope around the given rates, in the ECB's XML namespace.
    private static string Envelope(string cubes) =>
        $"""
        <gesmes:Envelope xmlns:gesmes="http://www.gesmes.org/xml/2002-08-01" xmlns="http://www.ecb.int/vocabulary/2002-08-01/eurofxref">
          <Cube>{cubes}</Cube>
        </gesmes:Envelope>
        """;
}
