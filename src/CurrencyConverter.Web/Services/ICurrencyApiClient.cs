using CurrencyConverter.Contracts;

namespace CurrencyConverter.Web.Services;

/// <summary>The UI's only way to reach the API.</summary>
public interface ICurrencyApiClient
{
    /// <summary>The currencies that can be converted. Throws <see cref="HttpRequestException"/> if they cannot be loaded.</summary>
    Task<IReadOnlyList<CurrencyResponse>> GetCurrenciesAsync(CancellationToken cancellationToken);

    /// <summary>Asks the API to convert the amount exactly as the user typed it; the API checks it.</summary>
    Task<ConvertResult> ConvertAsync(string fromCurrency, string toCurrency, string? amount, CancellationToken cancellationToken);
}
