using CurrencyConverter.Core.Rates;

namespace CurrencyConverter.Core.Conversion;

public sealed class CurrencyConversionService(IExchangeRateProvider rates) : ICurrencyConversionService
{
    /// <summary>The largest amount accepted: one trillion.</summary>
    public const decimal MaxAmount = 1_000_000_000_000m;

    private readonly IExchangeRateProvider _rates = rates;

    public Task<ConversionOutcome> ConvertAsync(ConversionRequest request, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
