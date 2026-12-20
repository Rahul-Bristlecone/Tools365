using FlaUI.Core.AutomationElements;
using Xunit;

namespace Tools365.FlaUI.Tests;

[Collection("Tools365 desktop")]
public sealed class FinanceWindowTests : DesktopTest
{
    private Window OpenCalculator()
    {
        SelectCategory("Finance");
        Invoke(Main, "GST Calculator");
        return WindowNamed("GST Calculator");
    }

    [Fact]
    public void ReactivatingKeepsTheExpandedFormAndReopeningStartsFresh()
    {
        var window = OpenCalculator();
        var price = ById(window, "AmountBox").AsTextBox();
        var initial = window.BoundingRectangle.Size;
        price.Text = "100";
        Invoke(window, "Calculate GST");
        var total = ById(window, "TotalText");
        Until(() => window.BoundingRectangle.Height > initial.Height &&
                    window.BoundingRectangle.Contains(total.BoundingRectangle),
            "The window did not fit the breakdown");
        var expanded = window.BoundingRectangle.Size;

        Invoke(Main, "CAGR Calculator");
        var second = WindowNamed("CAGR Calculator");
        Invoke(Main, "GST Calculator");
        Assert.Equal(expanded, window.BoundingRectangle.Size);
        Assert.Equal("100", price.Text);
        CloseTool(window);

        Invoke(Main, "GST Calculator");
        var reopened = WindowNamed("GST Calculator");
        Assert.Empty(ById(reopened, "AmountBox").AsTextBox().Text);
        Until(() => reopened.BoundingRectangle.Size == initial, "The new form kept the expanded height");
        Assert.True(ById(second, "InitialValueBox").IsEnabled);
    }

    [Fact]
    public void TaxInclusivePriceShowsBreakdownAndEditingClearsIt()
    {
        var window = OpenCalculator();
        var price = ById(window, "AmountBox").AsTextBox();
        Assert.Equal("18", ById(window, "RateBox").AsTextBox().Text);
        ById(window, "ModeBox").AsComboBox().Select(1);
        price.Text = "1499";
        Invoke(window, "Calculate GST");
        Assert.Equal($"₹{1270.34m:N2}", ById(window, "BasePriceText").Name);
        Assert.Equal($"₹{228.66m:N2}", ById(window, "TaxText").Name);
        Assert.Equal($"₹{1499m:N2}", ById(window, "TotalText").Name);
        price.Text = "";
        Until(() => window.FindFirstDescendant(cf => cf.ByAutomationId("BasePriceText")) == null,
            "Old price still visible");
    }

    [Fact]
    public void NegativeTaxRateShowsWarningAndAcceptsCorrection()
    {
        var window = OpenCalculator();
        ById(window, "AmountBox").AsTextBox().Text = "100";
        var rate = ById(window, "RateBox").AsTextBox();
        rate.Text = "-1";
        Invoke(window, "Calculate GST");
        ById(window, "ResultBar");
        Assert.Null(window.FindFirstDescendant(cf => cf.ByAutomationId("BasePriceText")));
        rate.Text = "0";
        Until(() => window.FindFirstDescendant(cf => cf.ByAutomationId("ResultBar")) == null,
            "Validation warning stayed visible after editing");
        Invoke(window, "Calculate GST");
        Assert.Equal($"₹{100m:N2}", ById(window, "BasePriceText").Name);
    }

    [Fact]
    public void ExclusivePriceShowsGstAndInclusiveTotal()
    {
        var window = OpenCalculator();
        Assert.Null(Main.FindFirstDescendant(cf => cf.ByName("Base price calculator")));
        ById(window, "AmountBox").AsTextBox().Text = "1499";
        Invoke(window, "Calculate GST");
        Assert.Equal($"₹{1499m:N2}", ById(window, "BasePriceText").Name);
        Assert.Equal($"₹{269.82m:N2}", ById(window, "TaxText").Name);
        Assert.Equal($"₹{1768.82m:N2}", ById(window, "TotalText").Name);
        ById(window, "ModeBox").AsComboBox().Select(1);
        Until(() => window.FindFirstDescendant(cf => cf.ByAutomationId("TotalText")) == null,
            "GST results should clear on mode change");
    }

    [Fact]
    public void CagrShowsAnnualGrowthAndPeriod()
    {
        SelectCategory("Finance");
        Invoke(Main, "CAGR Calculator");
        var window = WindowNamed("CAGR Calculator");
        ById(window, "InitialValueBox").AsTextBox().Text = "100";
        ById(window, "FinalValueBox").AsTextBox().Text = "121";
        ById(window, "YearsBox").AsTextBox().Text = "2";
        Invoke(window, "Calculate CAGR");
        Assert.Equal($"{10:F2}%", ById(window, "CagrText").Name);
        Assert.Equal("2 years", ById(window, "PeriodText").Name);
    }

    [Fact]
    public void EpfShowsContributionsAndCorpus()
    {
        SelectCategory("Finance");
        Invoke(Main, "EPF Calculator");
        var window = WindowNamed("EPF Calculator");
        ById(window, "MonthlySalaryBox").AsTextBox().Text = "10000";
        ById(window, "YearsBox").AsTextBox().Text = "1";
        ById(window, "AnnualReturnBox").AsTextBox().Text = "0";
        Invoke(window, "Calculate EPF");
        Assert.Equal($"₹{2400:N2}", ById(window, "MonthlyText").Name);
        Assert.Equal($"₹{28800:N2}", ById(window, "ContributedText").Name);
        Assert.Equal($"₹{0:N2}", ById(window, "EarningsText").Name);
        Assert.Equal($"₹{28800:N2}", ById(window, "CorpusText").Name);
    }
}
