namespace CurrencyConverter.Contracts;

/// <summary>One supported currency, as returned by GET /api/v1/currencies.</summary>
public sealed record CurrencyResponse(string Code, string Name, int MinorUnits);
