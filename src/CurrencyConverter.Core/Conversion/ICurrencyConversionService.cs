using CurrencyConverter.Core.Currencies;

namespace CurrencyConverter.Core.Conversion;

public interface ICurrencyConversionService
{
    /// <summary>The currencies that can be converted today, sorted by code.</summary>
    Task<IReadOnlyList<CurrencyInfo>> GetCurrenciesAsync(CancellationToken cancellationToken);

    /// <summary>Validates the request and converts it at the latest rates.</summary>
    Task<ConversionOutcome> ConvertAsync(ConversionRequest request, CancellationToken cancellationToken);
}
