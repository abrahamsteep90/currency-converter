namespace CurrencyConverter.Contracts;

/// <summary>A conversion, as returned by GET /api/v1/convert.</summary>
public sealed record ConversionResponse(
    string From,
    string To,
    decimal Amount,
    decimal ConvertedAmount,
    decimal Rate,
    DateOnly RateDate,
    string Source);
