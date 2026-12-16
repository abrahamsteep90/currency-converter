namespace CurrencyConverter.Core.Currencies;

/// <summary>A currency's display name and its ISO 4217 minor units (decimal places): 2 for GBP, 0 for JPY.</summary>
public sealed record CurrencyInfo(CurrencyCode Code, string Name, int MinorUnits);
