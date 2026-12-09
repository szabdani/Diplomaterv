using DataProcessor.Processing.Mappers;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Pure unit tests for the Capology wage-string parser that converts to EUR and detects the source currency
/// </summary>
public class WageParserTests
{
    [Fact]
    public void Euro_wage_is_kept_as_is()
    {
        var parsed = WageParser.Parse("€ 264,231");
        Assert.Equal(264231m, parsed.AmountEur);
        Assert.Equal("EUR", parsed.SourceCurrency);
    }

    [Fact]
    public void Pound_wage_is_converted_to_euros()
    {
        // 350,000 GBP * 1.14 = 399,000 EUR
        var parsed = WageParser.Parse("£ 350,000");
        Assert.Equal(399000m, parsed.AmountEur);
        Assert.Equal("GBP", parsed.SourceCurrency);
    }

    [Fact]
    public void Pound_conversion_rounds_to_whole_euros()
    {
        // 182,077 GBP * 1.14 = 207,567.78 -> 207,568
        var parsed = WageParser.Parse("£ 182,077");
        Assert.Equal(207568m, parsed.AmountEur);
        Assert.Equal("GBP", parsed.SourceCurrency);
    }

    [Theory]
    [InlineData("-")]
    [InlineData("–")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Missing_wage_parses_to_null_amount(string? raw)
    {
        var parsed = WageParser.Parse(raw);
        Assert.Null(parsed.AmountEur);
    }

    [Fact]
    public void Missing_euro_wage_still_reports_eur_currency()
    {
        Assert.Equal("EUR", WageParser.Parse("-").SourceCurrency);
    }

    [Fact]
    public void Large_annual_euro_wage_strips_commas()
    {
        var parsed = WageParser.Parse("€ 13,740,000");
        Assert.Equal(13740000m, parsed.AmountEur);
        Assert.Equal("EUR", parsed.SourceCurrency);
    }

    [Fact]
    public void Small_pound_wage_converts()
    {
        // 808 GBP * 1.14 = 921.12 -> 921
        var parsed = WageParser.Parse("£ 808");
        Assert.Equal(921m, parsed.AmountEur);
    }

    [Theory]
    [InlineData("£ 350,000", "GBP")]
    [InlineData("€ 264,231", "EUR")]
    [InlineData("350,000", "EUR")]   // no symbol -> defaults to euro
    [InlineData("-", "EUR")]
    public void DetectCurrency_reads_the_symbol(string raw, string expected)
    {
        Assert.Equal(expected, WageParser.DetectCurrency(raw));
    }
}