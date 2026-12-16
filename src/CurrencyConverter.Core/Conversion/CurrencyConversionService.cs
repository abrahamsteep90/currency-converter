using System.Globalization;
using CurrencyConverter.Core.Currencies;
using CurrencyConverter.Core.Rates;

namespace CurrencyConverter.Core.Conversion;

public sealed class CurrencyConversionService(IExchangeRateProvider rates) : ICurrencyConversionService
{
    /// <summary>The largest amount accepted: one trillion.</summary>
    public const decimal MaxAmount = 1_000_000_000_000m;

    public async Task<IReadOnlyList<CurrencyInfo>> GetCurrenciesAsync(CancellationToken cancellationToken)
    {
        var table = await rates.GetLatestAsync(cancellationToken).ConfigureAwait(false);

        // Only currencies we have ISO 4217 data for, the same rule ConvertAsync applies.
        return
        [
            .. table.Currencies
                .Select(code => Iso4217.TryGet(code, out var currency) ? currency : null)
                .OfType<CurrencyInfo>()
                .OrderBy(currency => currency.Code.Value, StringComparer.Ordinal),
        ];
    }

    public async Task<ConversionOutcome> ConvertAsync(ConversionRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var table = await rates.GetLatestAsync(cancellationToken).ConfigureAwait(false);

        // Each check adds its error and returns null, so every problem is reported at once.
        var errors = new Dictionary<string, string[]>();
        var from = ValidateCurrency(request.From, "from", table, errors);
        var to = ValidateCurrency(request.To, "to", table, errors);
        var amount = ValidateAmount(ParseAsBefore(request.Amount), from, errors);

        if (from is null || to is null || amount is null)
        {
            return new ConversionOutcome.Invalid(errors);
        }

        if (!table.TryGetRate(from.Code, to.Code, out var rawRate))
        {
            throw new InvalidOperationException("Both currencies were checked against this table, so it must have a rate.");
        }

        // The rate shown is the rate used: converted amount = amount × quoted rate.
        var rate = MoneyRounding.QuoteRate(rawRate);
        var convertedAmount = MoneyRounding.ToMinorUnits(amount.Value * rate, to.MinorUnits);

        return new ConversionOutcome.Success(new ConversionResult(
            from.Code,
            to.Code,
            MoneyRounding.ToMinorUnits(amount.Value, from.MinorUnits),
            convertedAmount,
            rate,
            table.Date));
    }

    private static CurrencyInfo? ValidateCurrency(string? text, string field, ExchangeRateTable table, Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            errors[field] = ["A currency code is required."];
            return null;
        }

        if (!CurrencyCode.TryParse(text, out var code))
        {
            errors[field] = [$"'{text}' is not a three-letter currency code."];
            return null;
        }

        // Supported means: in today's rates, and in our ISO 4217 table (for its minor units).
        if (!table.Currencies.Contains(code) || !Iso4217.TryGet(code, out var currency))
        {
            errors[field] = [$"{code} is not a supported currency."];
            return null;
        }

        return currency;
    }

    private static decimal? ValidateAmount(decimal? amount, CurrencyInfo? from, Dictionary<string, string[]> errors)
    {
        var error = amount switch
        {
            null => "An amount is required.",
            <= 0m => "The amount must be greater than 0.",
            > MaxAmount => string.Create(CultureInfo.InvariantCulture, $"The amount must be at most {MaxAmount:N0}."),
            { } value when from is not null && decimal.Round(value, from.MinorUnits) != value => TooManyDecimals(from),
            _ => null,
        };

        if (error is null)
        {
            return amount;
        }

        errors["amount"] = [error];
        return null;
    }

    // Red phase only: reads the text the way ASP.NET's query binding did, so the new tests show the old behaviour.
    private static decimal? ParseAsBefore(string? text) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : null;

    private static string TooManyDecimals(CurrencyInfo currency) =>
        currency.MinorUnits == 0
            ? $"{currency.Code} amounts must be whole numbers."
            : string.Create(CultureInfo.InvariantCulture, $"{currency.Code} amounts can have at most {currency.MinorUnits} decimal places.");
}
