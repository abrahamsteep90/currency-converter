using Bunit;
using CurrencyConverter.Contracts;
using CurrencyConverter.Web.Pages;
using CurrencyConverter.Web.Services;
using CurrencyConverter.Web.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace CurrencyConverter.Web.Tests.Pages;

public class HomeTests : BunitContext
{
    private static readonly DateOnly RateDate = new(2026, 12, 14);

    private readonly FakeCurrencyApiClient _api = new();

    [Fact]
    public void Both_lists_offer_every_currency_starting_with_GBP_to_USD()
    {
        var page = RenderHome();

        Assert.Equal(["EUR", "GBP", "JPY", "USD"], page.FindAll("#from option").Select(option => option.GetAttribute("value")));
        Assert.Equal(4, page.FindAll("#to option").Count);
        Assert.Equal("GBP — Pound sterling", page.Find("#from option[value=GBP]").TextContent);
        Assert.Equal("GBP", page.Find("#from").GetAttribute("value"));
        Assert.Equal("USD", page.Find("#to").GetAttribute("value"));
    }

    [Fact]
    public void Converting_sends_the_inputs_and_shows_the_result_with_its_rate_and_date()
    {
        _api.NextResult = Converted("GBP", "USD", 100.00m, 128.73m, 1.28732m);
        var page = RenderHome();

        page.Find("#amount").Change("100");
        page.Find("form").Submit();

        Assert.Equal(("GBP", "USD", "100"), _api.LastRequest);
        Assert.Equal("100.00 GBP = 128.73 USD", page.Find("#result-amounts").TextContent);
        var details = page.Find("#result-details").TextContent;
        Assert.Contains("1 GBP = 1.28732 USD", details, StringComparison.Ordinal);
        Assert.Contains("ECB reference rate for 14 Dec 2026", details, StringComparison.Ordinal);
        Assert.Contains("Indicative only", details, StringComparison.Ordinal);
    }

    // A text field, so the browser never changes or drops what was typed; the API judges it and explains any problem.
    [Theory]
    [InlineData("1,5")]
    [InlineData("1e3")]
    public void The_amount_is_sent_exactly_as_typed(string typed)
    {
        _api.NextResult = new ConvertResult.Rejected(new Dictionary<string, string[]> { ["amount"] = ["Not a valid amount."] });
        var page = RenderHome();
        var amount = page.Find("#amount");
        Assert.Equal("text", amount.GetAttribute("type"));
        Assert.Equal("decimal", amount.GetAttribute("inputmode"));

        amount.Change(typed);
        page.Find("form").Submit();

        Assert.Equal(("GBP", "USD", typed), _api.LastRequest);
        Assert.Equal(typed, page.Find("#amount").GetAttribute("value"));
    }

    [Fact]
    public void Amounts_use_the_currency_decimals_and_thousands_separators()
    {
        _api.NextResult = Converted("GBP", "JPY", 100.00m, 20837m, 208.372m);
        var page = RenderHome();

        page.Find("#to").Change("JPY");
        page.Find("#amount").Change("100");
        page.Find("form").Submit();

        Assert.Equal("100.00 GBP = 20,837 JPY", page.Find("#result-amounts").TextContent);
    }

    [Fact]
    public void Errors_from_the_API_are_shown_next_to_their_field()
    {
        _api.NextResult = new ConvertResult.Rejected(new Dictionary<string, string[]> { ["amount"] = ["The amount must be greater than 0."] });
        var page = RenderHome();

        page.Find("#amount").Change("-5");
        page.Find("form").Submit();

        Assert.Equal("The amount must be greater than 0.", page.Find("#amount-error").TextContent);
        Assert.Empty(page.FindAll("#result-amounts"));
    }

    [Fact]
    public void A_failure_is_shown_as_an_alert()
    {
        _api.NextResult = new ConvertResult.Failed("Exchange rates are unavailable right now. Please try again later.");
        var page = RenderHome();

        page.Find("#amount").Change("100");
        page.Find("form").Submit();

        Assert.Equal("Exchange rates are unavailable right now. Please try again later.", page.Find("[role=alert]").TextContent);
    }

    [Fact]
    public void Changing_an_input_clears_a_result_that_no_longer_matches()
    {
        _api.NextResult = Converted("GBP", "USD", 100.00m, 128.73m, 1.28732m);
        var page = RenderHome();
        page.Find("#amount").Change("100");
        page.Find("form").Submit();

        page.Find("#amount").Change("200");

        Assert.Empty(page.FindAll("#result-amounts"));
    }

    // A shown result always matches the inputs. A slow reply (the free hosting plan can take 30 seconds after an
    // idle spell) must not bring back a result for values the user has changed while waiting.
    [Fact]
    public async Task A_reply_for_inputs_that_changed_while_converting_is_not_shown()
    {
        var reply = new TaskCompletionSource<ConvertResult>();
        _api.PendingReply = reply;
        var page = RenderHome();
        page.Find("#amount").Change("100");
        var converting = page.Find("form").SubmitAsync();

        page.Find("#to").Change("JPY");
        reply.SetResult(Converted("GBP", "USD", 100.00m, 128.73m, 1.28732m));
        await converting;

        Assert.Empty(page.FindAll("#result-amounts"));
        Assert.False(page.Find("button[type=submit]").HasAttribute("disabled"), "Convert should be usable again.");
    }

    // Field errors sit above the Convert button. Removing one as soon as the field changes would move the
    // button while the user is clicking it, and the click would be lost. They go at the next conversion.
    [Fact]
    public void Field_errors_stay_until_the_next_conversion()
    {
        _api.NextResult = new ConvertResult.Rejected(new Dictionary<string, string[]> { ["amount"] = ["The amount must be greater than 0."] });
        var page = RenderHome();
        page.Find("#amount").Change("-5");
        page.Find("form").Submit();

        page.Find("#amount").Change("5");

        Assert.Equal("The amount must be greater than 0.", page.Find("#amount-error").TextContent);
    }

    [Fact]
    public void If_the_currencies_cannot_load_it_says_so_and_cannot_convert()
    {
        var api = new FakeCurrencyApiClient { Currencies = null };
        Services.AddSingleton<ICurrencyApiClient>(api);

        var page = Render<Home>();

        Assert.Equal("The currency list could not be loaded. Please refresh the page to try again.", page.Find("[role=alert]").TextContent);
        Assert.True(page.Find("button[type=submit]").HasAttribute("disabled"));
    }

    private IRenderedComponent<Home> RenderHome()
    {
        Services.AddSingleton<ICurrencyApiClient>(_api);
        return Render<Home>();
    }

    private static ConvertResult.Converted Converted(string from, string to, decimal amount, decimal converted, decimal rate) =>
        new(new ConversionResponse(from, to, amount, converted, rate, RateDate, "European Central Bank reference rates"));
}
