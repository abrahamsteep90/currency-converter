using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CurrencyConverter.Contracts;

namespace CurrencyConverter.Web.Services;

public sealed class CurrencyApiClient(HttpClient http) : ICurrencyApiClient
{
    private const string RatesUnavailable = "Exchange rates are unavailable right now. Please try again later.";
    private const string ConversionFailed = "The conversion failed. Please try again.";

    public async Task<IReadOnlyList<CurrencyResponse>> GetCurrenciesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await http.GetFromJsonAsync<CurrencyResponse[]>(new Uri("api/v1/currencies", UriKind.Relative), cancellationToken) ?? [];
        }
        catch (Exception exception) when (exception is not HttpRequestException && !cancellationToken.IsCancellationRequested)
        {
            // A timeout or a reply that is not the expected JSON: either way the list could not be loaded,
            // which is what HttpRequestException means to the page.
            throw new HttpRequestException("The currency list could not be loaded.", exception);
        }
    }

    public async Task<ConvertResult> ConvertAsync(string fromCurrency, string toCurrency, string? amount, CancellationToken cancellationToken)
    {
        // A missing amount is left out, so the API reports it with the same message as any other input problem.
        var query = $"api/v1/convert?from={Uri.EscapeDataString(fromCurrency)}&to={Uri.EscapeDataString(toCurrency)}";
        if (!string.IsNullOrEmpty(amount))
        {
            query += "&amount=" + Uri.EscapeDataString(amount);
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
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Network errors, timeouts, unreadable replies: the user can only try again. Only the caller's own
            // cancellation passes through unchanged.
            return new ConvertResult.Failed(ConversionFailed);
        }
    }

    private static async Task<Dictionary<string, string[]>?> ReadErrors(HttpResponseMessage response, CancellationToken cancellationToken) =>
        (await response.Content.ReadFromJsonAsync<ValidationProblem>(cancellationToken))?.Errors;

    // The part of the API's Problem Details response the UI needs.
    private sealed record ValidationProblem(Dictionary<string, string[]>? Errors);
}
