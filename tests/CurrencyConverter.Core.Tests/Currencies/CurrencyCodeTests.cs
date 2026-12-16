using CurrencyConverter.Core.Currencies;

namespace CurrencyConverter.Core.Tests.Currencies;

public class CurrencyCodeTests
{
    [Theory]
    [InlineData("GBP", "GBP")]
    [InlineData("gbp", "GBP")]
    [InlineData("uSd", "USD")]
    public void TryParse_accepts_three_letters_and_upper_cases_them(string text, string expected)
    {
        var parsed = CurrencyCode.TryParse(text, out var code);

        Assert.True(parsed);
        Assert.Equal(expected, code!.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("GB")]
    [InlineData("GBPX")]
    [InlineData("G1P")]
    [InlineData("G P")]
    [InlineData(" GBP")]
    [InlineData("ÄBC")] // a letter, but not A–Z
    public void TryParse_rejects_anything_that_is_not_three_letters_A_to_Z(string? text)
    {
        var parsed = CurrencyCode.TryParse(text, out var code);

        Assert.False(parsed);
        Assert.Null(code);
    }

    [Fact]
    public void Parse_returns_the_upper_case_code()
    {
        Assert.Equal("GBP", CurrencyCode.Parse("gbp").Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("GB")]
    [InlineData("G1P")]
    public void Parse_throws_FormatException_for_an_invalid_code(string text)
    {
        var exception = Assert.Throws<FormatException>(() => CurrencyCode.Parse(text));

        Assert.Contains($"'{text}'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_throws_ArgumentNullException_for_null()
    {
        Assert.Throws<ArgumentNullException>(() => CurrencyCode.Parse(null!));
    }

    [Fact]
    public void Codes_with_the_same_letters_are_equal()
    {
        Assert.Equal(Parse("GBP"), Parse("gbp"));
    }

    [Fact]
    public void ToString_returns_the_code()
    {
        Assert.Equal("JPY", Parse("jpy").ToString());
    }

    private static CurrencyCode Parse(string text)
    {
        Assert.True(CurrencyCode.TryParse(text, out var code), $"'{text}' should parse.");
        return code;
    }
}
