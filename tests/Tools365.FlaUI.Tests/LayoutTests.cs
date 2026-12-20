using FlaUI.Core.AutomationElements;
using Xunit;

namespace Tools365.FlaUI.Tests;

[Collection("Tools365 desktop")]
public sealed class LayoutTests : DesktopTest
{
    // The WinUI ComboBox template includes a focus highlight with Margin="-4".
    // UI Automation includes it in the bounds even when it is invisible.
    private static System.Drawing.Rectangle ComboField(AutomationElement combo) =>
        System.Drawing.Rectangle.Inflate(combo.BoundingRectangle, -4, -4);

    private Window Open(string category, string title)
    {
        SelectCategory(category);
        Invoke(Main, title);
        return WindowNamed(title);
    }

    private static AutomationElement Named(Window window, string name)
    {
        AutomationElement? control = null;
        Until(() => (control = window.FindFirstDescendant(cf => cf.ByName(name))) != null, $"Missing {name}");
        return control!;
    }

    [Fact]
    public void ElectricityCountAndGapsMatchHeaders()
    {
        var window = Open("Family", "Electricity Cost Estimator");
        var appliance = ComboField(ById(window, "ApplianceBox"));
        var count = ById(window, "CountBox").BoundingRectangle;
        var watts = ById(window, "WattsBox").BoundingRectangle;
        var hours = ById(window, "HoursBox").BoundingRectangle;
        Assert.InRange(Math.Abs(ById(window, "CountHeader").BoundingRectangle.Left - count.Left), 0, 1);
        int gap = watts.Left - count.Right;
        Assert.True(gap > 0);
        Assert.InRange(Math.Abs(count.Left - appliance.Right - gap), 0, 1);
        Assert.InRange(Math.Abs(hours.Left - watts.Right - gap), 0, 1);
        var remove = Named(window, "Remove appliance").BoundingRectangle;
        Assert.Equal(remove.Width, remove.Height);
        foreach (var field in new[] { appliance, watts, hours, remove })
        {
            Assert.InRange(Math.Abs(field.Top - count.Top), 0, 1);
            Assert.InRange(Math.Abs(field.Height - count.Height), 0, 1);
        }
        var heading = ById(window, "AppliancesHeading").BoundingRectangle;
        var add = ById(window, "AddApplianceButton").BoundingRectangle;
        Assert.True(heading.Right < add.Left && heading.Top < add.Bottom && heading.Bottom > add.Top);
    }

    [Fact]
    public void TextDropdownAndSpinnerFieldsMatch()
    {
        var window = Open("Technology", "DB Connection String Generator");
        var text = ById(window, "ServerBox");
        var number = ById(window, "PortBox");
        var provider = ById(window, "ProviderComboBox");
        Until(() => text.BoundingRectangle.Height == number.BoundingRectangle.Height &&
                    text.BoundingRectangle.Top == number.BoundingRectangle.Top &&
                    Math.Abs(ComboField(provider).Height - number.BoundingRectangle.Height) <= 1,
            "Database fields do not have matching heights");
    }

    [Fact]
    public void VikramSamvatShowsDirectionBesideGregorianDate()
    {
        var window = Open("Family", "Vikram Samvat Converter");
        var direction = ById(window, "DirectionComboBox").AsComboBox();
        var picker = ById(window, "GregorianDatePicker");
        Until(() =>
        {
            var field = ComboField(direction);
            var date = picker.BoundingRectangle;
            return field.Right < date.Left && field.Top < date.Bottom && date.Top < field.Bottom;
        }, "Direction and Gregorian date should share a row");

        direction.Select(1);
        ById(window, "VsYearBox");
        Assert.Null(window.FindFirstDescendant(cf => cf.ByAutomationId("GregorianDatePicker")));
        Invoke(window, "Convert");
        Until(() => ById(window, "SourceValueText").Name.Contains("Chaitra"), "Reverse conversion failed");
        direction.Select(0);
        ById(window, "GregorianDatePicker");
        Invoke(window, "Convert");
        Until(() => !ById(window, "SourceValueText").Name.Contains("Chaitra"), "Gregorian conversion failed");
    }

    [Fact]
    public void VaccinationOpensWithoutFloatingPrompt()
    {
        var window = Open("Family", "Vaccination Tracker");
        Until(() => ById(window, "ChildDateOfBirthPicker").IsEnabled, "Profile did not load");
        Assert.Null(window.FindFirstDescendant(cf => cf.ByAutomationId("StatusBar")));
    }

    [Fact]
    public void AgeActionSitsBesideTheDate()
    {
        var window = Open("Utility", "Age Calculator");
        var picker = ById(window, "DateOfBirthPicker").BoundingRectangle;
        var action = Named(window, "Calculate age").BoundingRectangle;
        Assert.True(picker.Right < action.Left);
        Assert.InRange(Math.Abs(picker.Bottom - action.Bottom), 0, 1);
    }

    [Fact]
    public void GradeAndCreditsHaveMatchingHeights()
    {
        var window = Open("Education", "GPA Calculator");
        Invoke(window, "Add course");
        var credits = Named(window, "Course credits");
        var grade = Named(window, "Course grade");
        // The newly added row can still be moving between the two UIA reads.
        Until(() =>
        {
            var text = credits.BoundingRectangle;
            var field = ComboField(grade);
            return text.Height > 0 && text.Height == field.Height && text.Top == field.Top;
        }, "Credits and grade did not settle at the same height and top edge");
    }

    [Fact]
    public void UnitsResultSitsBesideCategoryAndUpdates()
    {
        var window = Open("Education", "Units Converter");
        var category = ById(window, "CategoryComboBox").BoundingRectangle;
        var result = ById(window, "ConversionFormulaText");
        var bounds = result.BoundingRectangle;
        Assert.True(bounds.Left > category.Right && bounds.Top < category.Bottom && bounds.Bottom > category.Top);
        var before = result.Name;
        Invoke(window, "Swap units");
        Until(() => result.Name != before, "Conversion did not update after swapping");
        ById(window, "CategoryComboBox").AsComboBox().Select(4);
        ById(window, "FromUnitComboBox").AsComboBox().Select(4);
        Until(() => result.Name.Contains("US cups"), "Units without a parenthesized symbol were not displayed");
    }

    [Fact]
    public void FormatSwapIsSmallerThanTheHeaderActionsAndChangesDirection()
    {
        SelectCategory("Technology");
        var button = Named(Main, "Exchange formats");
        var swap = button.BoundingRectangle;
        var star = Named(Main, "Add YAML / JSON Converter to Home").BoundingRectangle;
        Assert.True(swap.Width < star.Width && swap.Height < star.Height);
        button.Click();
        Invoke(Main, "YAML / JSON Converter");
        var window = WindowNamed("YAML / JSON Converter");
        var direction = ById(window, "DirectionComboBox").AsComboBox();
        Until(() => direction.SelectedItem?.Name == "JSON to YAML", "Card did not swap conversion direction");
    }
}
