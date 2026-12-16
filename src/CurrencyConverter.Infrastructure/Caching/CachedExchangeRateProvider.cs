using CurrencyConverter.Core.Rates;
using Microsoft.Extensions.Logging;

namespace CurrencyConverter.Infrastructure.Caching;

/// <summary>
/// Keeps the latest rate table in memory and refreshes it hourly. If a refresh fails it keeps serving
/// the last good table, and waits a few minutes before trying again.
/// </summary>
public sealed class CachedExchangeRateProvider(
    IExchangeRateProvider source,
    TimeProvider time,
    ILogger<CachedExchangeRateProvider> logger) : IExchangeRateProvider
{
    /// <summary>How long a fetched table is used before it is refreshed.</summary>
    public static readonly TimeSpan FreshFor = TimeSpan.FromHours(1);

    /// <summary>After a failed refresh, how long the last good table is used before trying again.</summary>
    public static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(5);

    private readonly IExchangeRateProvider _source = source;
    private readonly TimeProvider _time = time;
    private readonly ILogger<CachedExchangeRateProvider> _logger = logger;

    public Task<ExchangeRateTable> GetLatestAsync(CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
