using System.Globalization;
using System.Xml.Linq;
using CurrencyConverter.Core.Currencies;
using CurrencyConverter.Core.Rates;

namespace CurrencyConverter.Infrastructure.Ecb;

/// <summary>Reads the ECB's daily euro reference rates (one small XML file, published each working day).</summary>
public sealed class EcbExchangeRateProvider(HttpClient http) : IExchangeRateProvider
{
    public static readonly Uri DailyRatesUri = new("https://www.ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml");

    // The file looks like: <Cube> <Cube time="2026-12-15"> <Cube currency="USD" rate="1.0733"/> ... </Cube> </Cube>
    private static readonly XNamespace Ecb = "http://www.ecb.int/vocabulary/2002-08-01/eurofxref";

    public async Task<ExchangeRateTable> GetLatestAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync(DailyRatesUri, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            var document = await XDocument.LoadAsync(stream, LoadOptions.None, cancellationToken).ConfigureAwait(false);

            return Parse(document);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Anything that goes wrong (HTTP status, network, timeout, unreadable file) means the same to callers.
            // Only the caller's own cancellation passes through unchanged.
            throw new ExchangeRatesUnavailableException("The ECB daily rates could not be fetched or read.", exception);
        }
    }

    private static ExchangeRateTable Parse(XDocument document)
    {
        var day = document.Descendants(Ecb + "Cube").FirstOrDefault(cube => cube.Attribute("time") is not null)
            ?? throw new FormatException("The file has no dated set of rates.");

        var date = DateOnly.ParseExact(day.Attribute("time")!.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture);

        var unitsPerEuro = new Dictionary<CurrencyCode, decimal>();
        foreach (var cube in day.Elements(Ecb + "Cube"))
        {
            var code = CurrencyCode.Parse(Required(cube, "currency"));
            var rate = decimal.Parse(Required(cube, "rate"), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
            unitsPerEuro.Add(code, rate);
        }

        if (unitsPerEuro.Count == 0)
        {
            throw new FormatException("The file has a date but no rates.");
        }

        // The table rejects rates of zero or less.
        return new ExchangeRateTable(date, unitsPerEuro);
    }

    private static string Required(XElement cube, string attribute) =>
        cube.Attribute(attribute)?.Value ?? throw new FormatException($"A rate has no '{attribute}' attribute.");
}
