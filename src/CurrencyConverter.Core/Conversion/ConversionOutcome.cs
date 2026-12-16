namespace CurrencyConverter.Core.Conversion;

/// <summary>Either a conversion or the reasons the request is invalid. Callers handle both with a switch.</summary>
public abstract record ConversionOutcome
{
    // A private constructor: Success and Invalid are the only possible outcomes.
    private ConversionOutcome()
    {
    }

    public sealed record Success(ConversionResult Result) : ConversionOutcome;

    /// <summary>Error messages by field name ("from", "to", "amount"), every problem at once.</summary>
    public sealed record Invalid(IReadOnlyDictionary<string, string[]> Errors) : ConversionOutcome;
}
