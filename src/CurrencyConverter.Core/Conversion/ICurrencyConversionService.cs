namespace CurrencyConverter.Core.Conversion;

public interface ICurrencyConversionService
{
    /// <summary>Validates the request and converts it at the latest rates.</summary>
    Task<ConversionOutcome> ConvertAsync(ConversionRequest request, CancellationToken cancellationToken);
}
