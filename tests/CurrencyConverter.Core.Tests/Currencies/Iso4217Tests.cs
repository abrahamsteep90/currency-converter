using CurrencyConverter.Core.Currencies;

namespace CurrencyConverter.Core.Tests.Currencies;

public class Iso4217Tests
{
    [Fact]
    public void TryGet_returns_the_name_and_minor_units()
    {
        var found = Iso4217.TryGet(Codes.Of("GBP"), out var info);

        Assert.True(found);
        Assert.Equal(new CurrencyInfo(Codes.Of("GBP"), "Pound sterling", 2), info);
    }

    [Theory]
    [InlineData("EUR", 2)]
    [InlineData("USD", 2)]
    [InlineData("HUF", 2)]
    [InlineData("IDR", 2)]
    [InlineData("JPY", 0)]
    [InlineData("KRW", 0)]
    [InlineData("ISK", 0)]
    public void Minor_units_follow_ISO_4217(string code, int expected)
    {
        Assert.True(Iso4217.TryGet(Codes.Of(code), out var info));
        Assert.Equal(expected, info.MinorUnits);
    }

    [Theory]
    [InlineData("XYZ")] // well-formed, but not a currency
    [InlineData("BGN")] // a real currency, replaced by the euro in Bulgaria and no longer published by the ECB
    public void TryGet_returns_false_for_a_currency_not_in_the_table(string code)
    {
        Assert.False(Iso4217.TryGet(Codes.Of(code), out var info));
        Assert.Null(info);
    }

    // The euro plus the 29 currencies in the ECB's daily file on 16 December 2026.
    public static TheoryData<string> EcbCurrencies =>
    [
        "EUR", "USD", "JPY", "CZK", "DKK", "GBP", "HUF", "PLN", "RON", "SEK",
        "CHF", "ISK", "NOK", "TRY", "AUD", "BRL", "CAD", "CNY", "HKD", "IDR",
        "ILS", "INR", "KRW", "MXN", "MYR", "NZD", "PHP", "SGD", "THB", "ZAR",
    ];

    [Theory]
    [MemberData(nameof(EcbCurrencies))]
    public void Has_an_entry_for_every_currency_the_ECB_publishes(string code)
    {
        Assert.True(Iso4217.TryGet(Codes.Of(code), out var info));
        Assert.Equal(code, info.Code.Value);
        Assert.False(string.IsNullOrWhiteSpace(info.Name));
    }
}
