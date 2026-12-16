using System.Diagnostics.CodeAnalysis;

namespace CurrencyConverter.Core.Currencies;

/// <summary>A three-letter currency code, such as GBP, always in upper case.</summary>
public sealed record CurrencyCode
{
    private CurrencyCode(string value) => Value = value;

    public string Value { get; }

    public static bool TryParse(string? text, [NotNullWhen(true)] out CurrencyCode? code)
    {
        throw new NotImplementedException();
    }

    public override string ToString() => Value;
}
