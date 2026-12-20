using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using Xunit;

namespace Tools365.FlaUI.Tests;

[Collection("Tools365 desktop")]
public sealed class FormConsistencyTests : DesktopTest
{
    private Window Open(string category, string title)
    {
        SelectCategory(category);
        Invoke(Main, title);
        return WindowNamed(title);
    }

    [Fact]
    public void OperatingExpensesReflectBothVehiclesAndClearAfterEditing()
    {
        var window = Open("Utility", "Petrol vs EV Cost Comparator");
        void Set(string id, string value) => ById(window, id).AsTextBox().Text = value;
        Set("DistanceBox", "1200");
        Set("PetrolEfficiencyBox", "15");
        Set("PetrolRateBox", "100");
        Set("PetrolOtherBox", "600");
        Set("EvEfficiencyBox", "6");
        Set("EvRateBox", "8");
        Set("EvOtherBox", "200");
        Invoke(window, "Compare costs");
        Assert.Contains("81,600.00", ById(window, "SavingsText").Name);
        Assert.StartsWith("EV saves", ById(window, "SavingsText").Name);
        Set("EvRateBox", "50");
        Until(() => window.FindFirstDescendant(cf => cf.ByAutomationId("SavingsText")) == null,
            "Stale costs after changing charging rate");
        Invoke(window, "Compare costs");
        Assert.StartsWith("Petrol saves", ById(window, "SavingsText").Name);
        Set("PetrolEfficiencyBox", "0");
        Invoke(window, "Compare costs");
        ById(window, "ValidationBar");
    }

    [Fact]
    public void TextComparisonOpensAtConverterSize()
    {
        var converter = Open("Technology", "YAML / JSON Converter");
        ById(converter, "DirectionComboBox");
        var size = converter.BoundingRectangle.Size;
        CloseTool(converter);
        var comparison = Open("Utility", "Text Difference Checker");
        var original = ById(comparison, "OriginalBox");
        Assert.Equal(size, comparison.BoundingRectangle.Size);
        Assert.True(original.BoundingRectangle.Height > size.Height / 2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GeneratingCodeMakesRoomForPreview(bool resized)
    {
        var window = Open("Utility", "QR Code Generator");
        var input = ById(window, "InputBox").AsTextBox();
        input.Text = "Tools365";
        if (resized)
        {
            window.Patterns.Transform.Pattern.Resize(640, 370);
            Until(() => window.BoundingRectangle.Height == 370, "Manual resize did not settle");
        }
        var initial = window.BoundingRectangle;
        Invoke(window, "Generate QR code");
        Until(() => ById(window, "SaveButton").IsEnabled, "Missing PNG");
        var preview = ById(window, "Preview");
        Until(() =>
        {
            var bounds = window.BoundingRectangle;
            return bounds.Height > initial.Height && bounds.Width == initial.Width &&
                   preview.BoundingRectangle.Height > 0 && bounds.Contains(preview.BoundingRectangle);
        }, "QR preview did not fit the expanded window");
    }

    [Fact]
    public void IdealWeightGroupsShortFields()
    {
        var window = Open("Health", "Ideal Weight Calculator");
        var height = ById(window, "HeightBox");
        var profile = ById(window, "ProfileComboBox");
        var formula = ById(window, "FormulaComboBox");
        Until(() => height.BoundingRectangle.Width < window.BoundingRectangle.Width / 3 &&
                    height.BoundingRectangle.Right < profile.BoundingRectangle.Left &&
                    profile.BoundingRectangle.Right < formula.BoundingRectangle.Left &&
                    Math.Abs(height.BoundingRectangle.Top - profile.BoundingRectangle.Top - 4) <= 1 &&
                    Math.Abs(height.BoundingRectangle.Height - profile.BoundingRectangle.Height + 8) <= 1,
            "Height and formula controls did not align");
    }

    [Theory]
    [InlineData("Education", "Units Converter", "InputValueBox")]
    [InlineData("Technology", "Cron Expression Generator", "IntervalBox")]
    [InlineData("Technology", "DB Connection String Generator", "PortBox")]
    [InlineData("Technology", "SSL Certificate Checker", "PortBox")]
    [InlineData("Technology", "Kubernetes Resource Calculator", "CurrentPodsBox")]
    [InlineData("Business", "Serial Number Generator", "StartingNumberBox")]
    public void ClickingOutsideDismissesCompactSpinner(string category, string title, string id)
    {
        SelectCategory(category);
        Invoke(Main, title);
        var window = WindowNamed(title == "Kubernetes Resource Calculator" ? "Kubernetes Capacity Planner" : title);
        if (id == "IntervalBox")
            ById(window, "ScheduleComboBox").AsComboBox().Select(1);
        var number = ById(window, id);
        var heading = window.FindFirstDescendant(cf => cf.ByControlType(ControlType.Text).And(cf.ByName(window.Name)));
        Assert.NotNull(heading);
        // WinUI exposes the spinner and its editable TextBox as separate peers.
        var edit = number.FindFirstDescendant(cf => cf.ByControlType(ControlType.Edit));
        Assert.NotNull(edit);
        bool Focused() => edit.Properties.HasKeyboardFocus.ValueOrDefault;
        window.Focus();
        edit.Focus();
        Until(Focused, "Number field did not receive focus");
        heading.Click();
        Until(() => !Focused(), "Clicking the heading left the number editor active");
        edit.Click();
        Until(Focused, "Spinner could not be reopened");
    }
}
