using Tools365.Finance;
using Xunit;

namespace Tools365.Tests;

public class BasePriceTests
{
    // Express money in hundredths and rates in basis points to keep theory data exact.
    [Theory]
    [InlineData(149900, 1800, 127034, 22866)]
    [InlineData(11800, 1800, 10000, 1800)]
    [InlineData(10550, 550, 10000, 550)]
    [InlineData(9999, 0, 9999, 0)]
    [InlineData(0, 1800, 0, 0)]
    [InlineData(1, 10000, 1, 0)]
    [InlineData(3, 10000, 2, 1)]
    public void PriceAndTaxReconcile(int total, int rate, int expectedBase, int expectedTax)
    {
        var result = BasePriceCalculation.Calculate(total / 100m, rate / 100m);
        Assert.Equal(expectedBase / 100m, result.BasePrice);
        Assert.Equal(expectedTax / 100m, result.Tax);
        Assert.Equal(total / 100m, result.BasePrice + result.Tax);
    }

    [Theory]
    [InlineData(-1, 18)]
    [InlineData(100, -1)]
    public void RejectsNegativeInputs(int price, int rate) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => BasePriceCalculation.Calculate(price, rate));
}
