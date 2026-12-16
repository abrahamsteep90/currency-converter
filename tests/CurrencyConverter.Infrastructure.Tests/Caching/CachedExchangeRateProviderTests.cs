using CurrencyConverter.Core.Currencies;
using CurrencyConverter.Core.Rates;
using CurrencyConverter.Infrastructure.Caching;
using CurrencyConverter.Infrastructure.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace CurrencyConverter.Infrastructure.Tests.Caching;

public class CachedExchangeRateProviderTests
{
    private static readonly ExchangeRateTable Monday = Table(new DateOnly(2026, 12, 14));
    private static readonly ExchangeRateTable Tuesday = Table(new DateOnly(2026, 12, 15));

    private readonly FakeTimeProvider _time = new();

    [Fact]
    public async Task The_first_request_fetches_the_rates()
    {
        var source = new ScriptedExchangeRateProvider().ThenReturns(Monday);

        Assert.Same(Monday, await GetLatest(Cache(source)));
        Assert.Equal(1, source.Calls);
    }

    [Fact]
    public async Task Requests_within_the_hour_use_the_cached_rates()
    {
        var source = new ScriptedExchangeRateProvider().ThenReturns(Monday);
        var cache = Cache(source);
        await GetLatest(cache);

        _time.Advance(TimeSpan.FromMinutes(59));

        Assert.Same(Monday, await GetLatest(cache));
        Assert.Equal(1, source.Calls);
    }

    [Fact]
    public async Task After_an_hour_the_rates_are_fetched_again()
    {
        var source = new ScriptedExchangeRateProvider().ThenReturns(Monday).ThenReturns(Tuesday);
        var cache = Cache(source);
        await GetLatest(cache);

        _time.Advance(CachedExchangeRateProvider.FreshFor);

        Assert.Same(Tuesday, await GetLatest(cache));
        Assert.Equal(2, source.Calls);
    }

    [Fact]
    public async Task If_a_refresh_fails_the_last_good_rates_are_kept()
    {
        var source = new ScriptedExchangeRateProvider().ThenReturns(Monday).ThenFails();
        var cache = Cache(source);
        await GetLatest(cache);

        _time.Advance(CachedExchangeRateProvider.FreshFor);

        Assert.Same(Monday, await GetLatest(cache));
        Assert.Equal(2, source.Calls);
    }

    [Fact]
    public async Task After_a_failed_refresh_it_waits_before_trying_again()
    {
        var source = new ScriptedExchangeRateProvider().ThenReturns(Monday).ThenFails().ThenReturns(Tuesday);
        var cache = Cache(source);
        await GetLatest(cache);
        _time.Advance(CachedExchangeRateProvider.FreshFor);
        await GetLatest(cache); // the refresh fails

        _time.Advance(CachedExchangeRateProvider.RetryAfterFailure - TimeSpan.FromSeconds(1));
        Assert.Same(Monday, await GetLatest(cache));
        Assert.Equal(2, source.Calls);

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.Same(Tuesday, await GetLatest(cache));
        Assert.Equal(3, source.Calls);
    }

    [Fact]
    public async Task With_no_rates_yet_a_failure_means_rates_are_unavailable()
    {
        var source = new ScriptedExchangeRateProvider().ThenFails();

        await Assert.ThrowsAsync<ExchangeRatesUnavailableException>(() => GetLatest(Cache(source)));
    }

    [Fact]
    public async Task With_no_rates_yet_the_next_request_tries_again()
    {
        var source = new ScriptedExchangeRateProvider().ThenFails().ThenReturns(Monday);
        var cache = Cache(source);
        await Assert.ThrowsAsync<ExchangeRatesUnavailableException>(() => GetLatest(cache));

        Assert.Same(Monday, await GetLatest(cache));
        Assert.Equal(2, source.Calls);
    }

    private CachedExchangeRateProvider Cache(ScriptedExchangeRateProvider source) =>
        new(source, _time, NullLogger<CachedExchangeRateProvider>.Instance);

    private static Task<ExchangeRateTable> GetLatest(CachedExchangeRateProvider cache) =>
        cache.GetLatestAsync(TestContext.Current.CancellationToken);

    private static ExchangeRateTable Table(DateOnly date) =>
        new(date, new Dictionary<CurrencyCode, decimal> { [CurrencyCode.Parse("USD")] = 1.0754m });
}
