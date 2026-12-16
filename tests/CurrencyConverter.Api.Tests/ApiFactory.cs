using CurrencyConverter.Core.Rates;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CurrencyConverter.Api.Tests;

/// <summary>Runs the real API in memory, with the given rates source in place of the ECB.</summary>
internal sealed class ApiFactory(IExchangeRateProvider rates) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IExchangeRateProvider>();
            services.AddSingleton(rates);
        });
}
