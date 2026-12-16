namespace CurrencyConverter.Core.Conversion;

/// <summary>A conversion as the caller asked for it, not yet validated.</summary>
public sealed record ConversionRequest(string? From, string? To, decimal? Amount);
