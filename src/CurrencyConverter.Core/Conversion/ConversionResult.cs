using CurrencyConverter.Core.Currencies;

namespace CurrencyConverter.Core.Conversion;

/// <summary>A completed conversion: ConvertedAmount = Amount × Rate, rounded to the target currency's minor units.</summary>
public sealed record ConversionResult(
    CurrencyCode From,
    CurrencyCode To,
    decimal Amount,
    decimal ConvertedAmount,
    decimal Rate,
    DateOnly RateDate);
