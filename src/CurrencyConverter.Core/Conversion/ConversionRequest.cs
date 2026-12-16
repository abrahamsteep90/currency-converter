namespace CurrencyConverter.Core.Conversion;

/// <summary>A conversion as the caller asked for it, not yet validated. The amount is the text the caller sent.</summary>
public sealed record ConversionRequest(string? From, string? To, string? Amount);
