using CurrencyConverter.Contracts;

namespace CurrencyConverter.Web.Services;

/// <summary>What the API said about a conversion: the result, the input problems, or a failure to show.</summary>
public abstract record ConvertResult
{
    // A private constructor: these three are the only possible results.
    private ConvertResult()
    {
    }

    public sealed record Converted(ConversionResponse Conversion) : ConvertResult;

    /// <summary>Error messages by field name ("from", "to", "amount").</summary>
    public sealed record Rejected(IReadOnlyDictionary<string, string[]> Errors) : ConvertResult;

    public sealed record Failed(string Message) : ConvertResult;
}
