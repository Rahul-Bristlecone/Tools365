using Tools365.Family;
using Tools365.Finance;
using Tools365.Utility;
using Xunit;

namespace Tools365.Tests;

public class NewToolTests
{
    [Fact]
    public void VehicleCostsIncludeFixedExpensesAndRoundOnlyAtTheEnd()
    {
        var petrol = VehicleCost.Calculate(1200, 15, 100, 600);
        var ev = VehicleCost.Calculate(1200, 6, 8, 200);
        Assert.Equal(7.17m, petrol.PerKm);
        Assert.Equal(8600m, petrol.Monthly);
        Assert.Equal(1800m, ev.Monthly);
        Assert.Equal(81600m, petrol.Yearly - ev.Yearly);
        Assert.Equal(4m, VehicleCost.Calculate(1, 3, 1, 0).Yearly);
        Assert.Equal(0m, VehicleCost.Calculate(100, 7, 0, 0).Yearly);
    }

    [Theory]
    [InlineData(0, 15, 100, 0)]
    [InlineData(500, 0, 8, 0)]
    [InlineData(500, 6, -8, 0)]
    [InlineData(500, 6, 8, -1)]
    public void VehicleCostsRejectInvalidInputs(int distance, int efficiency, int rate, int other)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => VehicleCost.Calculate(distance, efficiency, rate, other));
    }

    [Theory]
    [InlineData(6, 5, 75000)]
    [InlineData(7, 6, 90000)]
    public void GratuityRoundsOnlyOverSixMonths(int months, int years, int amount)
    {
        var estimate = Gratuity.Estimate(26000, 5, months);
        Assert.Equal(years, estimate.ServiceYears);
        Assert.Equal(amount, estimate.Payable);
    }

    [Fact]
    public void GratuityShowsGrossAndAppliesCeiling()
    {
        var estimate = Gratuity.Estimate(260000, 20, 0);
        Assert.Equal(3000000m, estimate.Gross);
        Assert.Equal(2000000m, estimate.Payable);
        Assert.Throws<ArgumentOutOfRangeException>(() => Gratuity.Estimate(50000, 5, 12));
        Assert.Throws<ArgumentOutOfRangeException>(() => Gratuity.Estimate(50000, 4, 11));
    }

    [Fact]
    public void ReturnDriveDoublesOnlyFuel()
    {
        var trip = RoadTrip.Estimate(100, 20, 100, 75, 25, 3, true);
        Assert.Equal(200m, trip.Distance);
        Assert.Equal(10m, trip.Litres);
        Assert.Equal(1100m, trip.Total);
        Assert.Equal(366.67m, trip.PerPerson);
        Assert.Throws<ArgumentOutOfRangeException>(() => RoadTrip.Estimate(100, 0, 100, 0, 0, 1, false));
    }

    [Fact]
    public void TextChangesRespectOptionsAndLineEndings()
    {
        var diff = TextComparison.Compare("one\r\ntwo", "one\nthree", false, false);
        Assert.Equal(1, diff.Added);
        Assert.Equal(1, diff.Removed);
        Assert.Contains("- two", diff.Report);
        Assert.Contains("+ three", diff.Report);
        Assert.Equal(0, TextComparison.Compare("A", "a", true, false).Added);
        Assert.Equal(1, TextComparison.Compare("A", "a", false, true).Added);
        Assert.Equal(0, TextComparison.Compare("  a ", "a", false, true).Added);
        Assert.Equal(1, TextComparison.Compare("", "a", false, false).Added);
    }

    [Fact]
    public void UnicodeQrCodeProducesPng()
    {
        byte[] png = QrCode.Generate("नमस्ते • Tools365");
        Assert.True(png.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
        Assert.Throws<ArgumentException>(() => QrCode.Generate("  "));
    }

    [Fact]
    public void ImageDimensionsRoundAndStayInBounds()
    {
        var size = new ImageSize(1920, 1080);
        Assert.Equal(720u, size.Scale(1280, true));
        Assert.Equal(1280u, size.Scale(720, false));
        Assert.Equal(1u, new ImageSize(400, 1).Scale(1, true));
        Assert.False(new ImageSize(0, 12).CanConvert);
        Assert.False(new ImageSize(10000, 10000).CanConvert);
    }
}
