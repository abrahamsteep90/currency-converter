using CurrencyConverter.Contracts;

namespace CurrencyConverter.Web.Services;

/// <summary>The UI's only way to reach the API.</summary>
public interface ICurrencyApiClient
{
    /// <summary>The currencies that can be converted. Throws if the API cannot be reached.</summary>
    Task<IReadOnlyList<CurrencyResponse>> GetCurrenciesAsync(CancellationToken cancellationToken);

    /// <summary>Asks the API to convert. The amount may be missing; the API reports that.</summary>
    Task<ConvertResult> ConvertAsync(string fromCurrency, string toCurrency, decimal? amount, CancellationToken cancellationToken);
}
