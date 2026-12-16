using CurrencyConverter.Api;
using CurrencyConverter.Core.Conversion;
using CurrencyConverter.Core.Rates;
using CurrencyConverter.Infrastructure.Caching;
using CurrencyConverter.Infrastructure.Ecb;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

// Rates: the ECB over HTTP, with timeouts, retries and a circuit breaker, behind the in-memory cache.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient<EcbExchangeRateProvider>()
    // The cache is a singleton and keeps this client for the app's lifetime. Recycling pooled
    // connections every 15 minutes still picks up DNS changes.
    .UseSocketsHttpHandler((handler, _) => handler.PooledConnectionLifetime = TimeSpan.FromMinutes(15))
    .SetHandlerLifetime(Timeout.InfiniteTimeSpan)
    .AddStandardResilienceHandler();
builder.Services.AddSingleton<IExchangeRateProvider>(services => new CachedExchangeRateProvider(
    services.GetRequiredService<EcbExchangeRateProvider>(),
    services.GetRequiredService<TimeProvider>(),
    services.GetRequiredService<ILogger<CachedExchangeRateProvider>>()));
builder.Services.AddSingleton<ICurrencyConversionService, CurrencyConversionService>();

var app = builder.Build();

// Errors become Problem Details (RFC 9457): no rates is a 503, a malformed request a 400, anything else a 500.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception => exception switch
    {
        ExchangeRatesUnavailableException => StatusCodes.Status503ServiceUnavailable,
        BadHttpRequestException badRequest => badRequest.StatusCode,
        _ => StatusCodes.Status500InternalServerError,
    },
});
app.UseStatusCodePages();

app.MapOpenApi();
app.MapHealthChecks("/health");
app.MapCurrencyEndpoints();

// The Blazor UI: its files, and index.html for any other path. Unknown /api paths stay 404s.
app.MapStaticAssets();
app.MapFallback("/api/{**path}", () => TypedResults.NotFound());
// index.html says which scripts to load, so browsers must check for a newer copy every time (a cheap
// 304 when nothing changed); otherwise they may keep an old one long after a deployment.
app.MapFallbackToFile("index.html", new StaticFileOptions
{
    OnPrepareResponse = file => file.Context.Response.Headers.CacheControl = "no-cache",
});

app.Run();
