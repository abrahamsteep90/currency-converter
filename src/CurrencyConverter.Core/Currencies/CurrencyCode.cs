using System.Diagnostics.CodeAnalysis;

namespace CurrencyConverter.Core.Currencies;

/// <summary>A three-letter currency code, such as GBP, always in upper case.</summary>
public sealed record CurrencyCode
{
    private CurrencyCode(string value) => Value = value;

    public string Value { get; }

    public static bool TryParse(string? text, [NotNullWhen(true)] out CurrencyCode? code)
    {
        if (text is { Length: 3 } && text.All(char.IsAsciiLetter))
        {
            code = new CurrencyCode(text.ToUpperInvariant());
            return true;
        }

        code = null;
        return false;
    }

    public override string ToString() => Value;
}
