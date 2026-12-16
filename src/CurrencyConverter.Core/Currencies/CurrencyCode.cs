using System.Diagnostics.CodeAnalysis;

namespace CurrencyConverter.Core.Currencies;

/// <summary>A three-letter currency code, such as GBP, always in upper case.</summary>
public sealed record CurrencyCode
{
    private CurrencyCode(string value) => Value = value;

    public string Value { get; }

    /// <summary>Parses a code that must be valid, such as one written in the source code.</summary>
    /// <exception cref="FormatException">The text is not three letters A–Z.</exception>
    public static CurrencyCode Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return TryParse(text, out var code)
            ? code
            : throw new FormatException($"'{text}' is not a currency code: expected three letters A-Z.");
    }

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
