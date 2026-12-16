using CurrencyConverter.Core.Rates;
using Microsoft.Extensions.Logging;

namespace CurrencyConverter.Infrastructure.Caching;

/// <summary>
/// Keeps the latest rate table in memory and refreshes it hourly. If a refresh fails it keeps serving
/// the last good table, and waits a few minutes before trying again.
/// </summary>
public sealed partial class CachedExchangeRateProvider(
    IExchangeRateProvider source,
    TimeProvider time,
    ILogger<CachedExchangeRateProvider> logger) : IExchangeRateProvider
{
    /// <summary>How long a fetched table is used before it is refreshed.</summary>
    public static readonly TimeSpan FreshFor = TimeSpan.FromHours(1);

    /// <summary>After a failed refresh, how long the last good table is used before trying again.</summary>
    public static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(5);

    // Replaced as a whole, never changed in place, so a reader always sees a consistent pair.
    private Snapshot? _snapshot;

    public async Task<ExchangeRateTable> GetLatestAsync(CancellationToken cancellationToken)
    {
        var snapshot = _snapshot;
        var now = time.GetUtcNow();

        if (snapshot is not null && now < snapshot.RefreshAfter)
        {
            return snapshot.Table;
        }

        try
        {
            var table = await source.GetLatestAsync(cancellationToken).ConfigureAwait(false);
            _snapshot = new Snapshot(table, now + FreshFor);
            return table;
        }
        catch (ExchangeRatesUnavailableException exception) when (snapshot is not null)
        {
            // With no rates at all the exception propagates instead (the API answers 503).
            LogRefreshFailed(logger, exception, snapshot.Table.Date);
            _snapshot = snapshot with { RefreshAfter = now + RetryAfterFailure };
            return snapshot.Table;
        }
    }

    // The logging code is generated at compile time, so a log call costs almost nothing.
    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not refresh the exchange rates; still serving the rates for {RateDate}.")]
    private static partial void LogRefreshFailed(ILogger logger, Exception exception, DateOnly rateDate);

    private sealed record Snapshot(ExchangeRateTable Table, DateTimeOffset RefreshAfter);
}
