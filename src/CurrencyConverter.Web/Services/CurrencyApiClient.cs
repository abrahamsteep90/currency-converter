using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CurrencyConverter.Contracts;

namespace CurrencyConverter.Web.Services;

public sealed class CurrencyApiClient(HttpClient http) : ICurrencyApiClient
{
    private const string RatesUnavailable = "Exchange rates are unavailable right now. Please try again later.";
    private const string ConversionFailed = "The conversion failed. Please try again.";

    public async Task<IReadOnlyList<CurrencyResponse>> GetCurrenciesAsync(CancellationToken cancellationToken) =>
        await http.GetFromJsonAsync<CurrencyResponse[]>(new Uri("api/v1/currencies", UriKind.Relative), cancellationToken) ?? [];

    public async Task<ConvertResult> ConvertAsync(string fromCurrency, string toCurrency, string? amount, CancellationToken cancellationToken)
    {
        // A missing amount is left out, so the API reports it with the same message as any other input problem.
        var query = $"api/v1/convert?from={Uri.EscapeDataString(fromCurrency)}&to={Uri.EscapeDataString(toCurrency)}";

        // Red phase only: sends the amount the way the decimal field did, so the new tests show the old behaviour.
        if (decimal.TryParse(amount, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
        {
            query += "&amount=" + value.ToString(CultureInfo.InvariantCulture);
        }

        try
        {
            using var response = await http.GetAsync(new Uri(query, UriKind.Relative), cancellationToken);

            return response.StatusCode switch
            {
                HttpStatusCode.OK => new ConvertResult.Converted(
                    await response.Content.ReadFromJsonAsync<ConversionResponse>(cancellationToken)
                        ?? throw new JsonException("The response was empty.")),
                HttpStatusCode.BadRequest => await ReadErrors(response, cancellationToken) is { Count: > 0 } errors
                    ? new ConvertResult.Rejected(errors)
                    : new ConvertResult.Failed(ConversionFailed),
                HttpStatusCode.ServiceUnavailable => new ConvertResult.Failed(RatesUnavailable),
                _ => new ConvertResult.Failed(ConversionFailed),
            };
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            return new ConvertResult.Failed(ConversionFailed);
        }
    }

    private static async Task<Dictionary<string, string[]>?> ReadErrors(HttpResponseMessage response, CancellationToken cancellationToken) =>
        (await response.Content.ReadFromJsonAsync<ValidationProblem>(cancellationToken))?.Errors;

    // The part of the API's Problem Details response the UI needs.
    private sealed record ValidationProblem(Dictionary<string, string[]>? Errors);
}
