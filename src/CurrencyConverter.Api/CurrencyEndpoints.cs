using System.Diagnostics;
using CurrencyConverter.Contracts;
using CurrencyConverter.Core.Conversion;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CurrencyConverter.Api;

internal static class CurrencyEndpoints
{
    private const string Source = "European Central Bank reference rates";

    public static void MapCurrencyEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/v1");
        api.MapGet("/currencies", GetCurrencies);
        api.MapGet("/convert", Convert);
    }

    private static async Task<Ok<CurrencyResponse[]>> GetCurrencies(ICurrencyConversionService service, CancellationToken cancellationToken)
    {
        var currencies = await service.GetCurrenciesAsync(cancellationToken);

        return TypedResults.Ok(currencies.Select(currency => new CurrencyResponse(currency.Code.Value, currency.Name, currency.MinorUnits)).ToArray());
    }

    // The query string binds to from, to and amount; an amount that is not a number is rejected with a 400 before this runs.
    private static async Task<Results<Ok<ConversionResponse>, ValidationProblem>> Convert(
        string? from,
        string? to,
        decimal? amount,
        ICurrencyConversionService service,
        CancellationToken cancellationToken)
    {
        var outcome = await service.ConvertAsync(new ConversionRequest(from, to, amount), cancellationToken);

        return outcome switch
        {
            ConversionOutcome.Success(var result) => TypedResults.Ok(new ConversionResponse(
                result.From.Value,
                result.To.Value,
                result.Amount,
                result.ConvertedAmount,
                result.Rate,
                result.RateDate,
                Source)),
            ConversionOutcome.Invalid(var errors) => TypedResults.ValidationProblem(errors),
            _ => throw new UnreachableException($"Unknown outcome {outcome.GetType().Name}."),
        };
    }
}
