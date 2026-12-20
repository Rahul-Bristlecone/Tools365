using System.Globalization;
using Tools365.Health;
using Xunit;

namespace Tools365.Tests;

public class BmiTests
{
    [Theory]
    [InlineData("en-IN", "70.", 70)]
    [InlineData("en-IN", " 70.50 ", 70.5)]
    [InlineData("de-DE", "70,50", 70.5)]
    [InlineData("en-US", ".5", 0.5)]
    public void DecimalInputRespectsCulture(string culture, string input, double expected)
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            Assert.Equal(expected, BmiMeasurements.Parse(input));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("-7")]
    [InlineData("70 kg")]
    [InlineData("1e3")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("1..0")]
    public void RejectsInvalidInput(string input) => Assert.Null(BmiMeasurements.Parse(input));

    [Fact]
    public void WeightConversionPreservesPrecision()
    {
        Assert.Equal(0.45359237, BmiMeasurements.ToKilograms(1)!.Value, 10);
        Assert.Equal(70.12345, BmiMeasurements.ToKilograms(BmiMeasurements.ToPounds(70.12345))!.Value, 10);
        Assert.Null(BmiMeasurements.ToPounds(null));
        Assert.Null(BmiMeasurements.ToKilograms(null));
    }

    [Theory]
    [InlineData("5", "9", 175.26)]
    [InlineData("5", "", 152.4)]
    [InlineData("", "70", 177.8)]
    public void ConvertsImperialParts(string feet, string inches, double cm) =>
        Assert.Equal(cm, BmiMeasurements.ToCentimeters(feet, inches)!.Value, 8);

    [Theory]
    [InlineData("", "")]
    [InlineData("5", "bad")]
    [InlineData("-1", "9")]
    [InlineData("0", "0")]
    public void InvalidHeightsDoNotBecomeValidConversions(string feet, string inches) =>
        Assert.Null(BmiMeasurements.ToCentimeters(feet, inches));

    [Fact]
    public void RoundedTwelveInchesCarriesToNextFoot() =>
        Assert.Equal((6d, 0d), BmiMeasurements.ToImperial(182.87));

    [Theory]
    [InlineData(null, 175d)]
    [InlineData(70d, null)]
    [InlineData(0d, 175d)]
    [InlineData(70d, -1d)]
    [InlineData(double.PositiveInfinity, 175d)]
    [InlineData(70d, double.Epsilon)]
    public void InvalidMeasurementsHaveNoBmi(double? kg, double? cm) =>
        Assert.Null(BmiMeasurements.Calculate(kg, cm));

    [Fact]
    public void CalculatesBmiFromKilogramsAndCentimeters() =>
        Assert.Equal(22.857142857, BmiMeasurements.Calculate(70, 175)!.Value, 8);
}
