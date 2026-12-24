using System.Globalization;
using MinhaComanda.Modules.Tab.Application;
using Xunit;

namespace MinhaComanda.Tests;

public sealed class MoneyInputParserTests
{
    [Theory]
    [InlineData("0,00", true)]
    [InlineData(" 0,00 ", true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("0,05", false)]
    [InlineData("10,00", false)]
    public void IsZeroPlaceholder_IdentifiesOnlyInitialPlaceholder(string? input, bool expected)
    {
        Assert.Equal(expected, MoneyInputParser.IsZeroPlaceholder(input));
    }

    [Theory]
    [InlineData("12", "12")]
    [InlineData("R$ 1.234,56", "1234.56")]
    [InlineData("1,234.56", "1234.56")]
    [InlineData("0,05", "0.05")]
    [InlineData("  r$ 10,50  ", "10.50")]
    public void TryParse_AcceptsSupportedFormats(string input, string expected)
    {
        Assert.True(MoneyInputParser.TryParse(input, out var amount));
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), amount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("-1")]
    [InlineData("abc")]
    [InlineData("1,2,3")]
    public void TryParse_RejectsInvalidInput(string? input)
    {
        Assert.False(MoneyInputParser.TryParse(input, out var amount));
        Assert.Equal(0m, amount);
    }
}
