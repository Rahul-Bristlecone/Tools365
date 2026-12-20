using System.Globalization;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using Xunit;

namespace Tools365.FlaUI.Tests;

[Collection("Tools365 desktop")]
public sealed class BmiWindowTests : DesktopTest
{
    private Window _bmi;

    public BmiWindowTests()
    {
        try
        {
            SelectCategory("Health");
            _bmi = OpenCalculator();
        }
        catch
        {
            Dispose();
            throw;
        }
    }
    private Window OpenCalculator()
    {
        Invoke(Main, "BMI Calculator");
        var window = WindowNamed("BMI Calculator");
        ById(window, "WeightKilogramsBox");
        return window;
    }

    private TextBox Field(string id) => ById(_bmi, id).AsTextBox();
    private void Set(string id, string value) => Field(id).Text = value;
    private void Expect(string id, string expected) =>
        Until(() => Field(id).Text == expected, $"{id} should contain '{expected}'");

    private bool Visible(string id) =>
        _bmi.FindFirstDescendant(cf => cf.ByAutomationId(id)) is { IsOffscreen: false };

    private void ExpectBmi(double expected)
    {
        Invoke(_bmi, "Calculate BMI");
        var result = ById(_bmi, "ResultText");
        Until(() => result.Name.StartsWith($"BMI: {expected:0.0}", StringComparison.Ordinal),
            $"Expected BMI {expected:0.0}");
    }

    [Fact]
    public void KeyboardTypingAndCaretCorrectionsPreserveSource()
    {
        var kg = Field("WeightKilogramsBox");
        kg.Focus();
        Until(() => kg.Properties.HasKeyboardFocus.Value, "BMI field did not receive focus");
        var separator = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
        foreach (var token in new[] { "7", "0", separator, "5" })
        {
            var expected = kg.Text + token;
            Assert.True(kg.Properties.HasKeyboardFocus.Value);
            Keyboard.Type(token);
            Expect("WeightKilogramsBox", expected);
        }
        foreach (var key in new[] { VirtualKeyShort.LEFT, VirtualKeyShort.LEFT, VirtualKeyShort.BACK })
        {
            Assert.True(kg.Properties.HasKeyboardFocus.Value);
            Keyboard.Type(key);
        }
        Expect("WeightKilogramsBox", $"7{separator}5");
        Assert.True(kg.Properties.HasKeyboardFocus.Value);
        Keyboard.Type("2");
        Expect("WeightKilogramsBox", $"72{separator}5");
        Expect("WeightPoundsBox", 159.8.ToString("F1"));
    }

    [Fact]
    public void MetricInputRetainsTrailingZerosAndClearsStaleResults()
    {
        Set("WeightKilogramsBox", 70d.ToString("F2"));
        Set("HeightCentimetersBox", "175");
        Expect("WeightPoundsBox", 154.3.ToString("F1"));
        Expect("WeightKilogramsBox", 70d.ToString("F2"));
        Expect("HeightFeetBox", "5");
        Expect("HeightInchesBox", 8.9.ToString("F1"));
        ExpectBmi(22.9);
        Set("WeightKilogramsBox", "");
        Expect("WeightPoundsBox", "");
        Until(() => !Visible("ResultText") && !Visible("ResultBar"), "Old BMI remained visible");
        Set("HeightCentimetersBox", "");
        Expect("HeightFeetBox", "");
        Expect("HeightInchesBox", "");
    }

    [Fact]
    public void ImperialInputConvertsAndRejectsMalformedInches()
    {
        Set("WeightPoundsBox", 154.32.ToString("F2"));
        Set("HeightFeetBox", "5");
        Set("HeightInchesBox", 9.5.ToString("F1"));
        Expect("WeightKilogramsBox", 70d.ToString("F1"));
        Expect("HeightCentimetersBox", 176.5.ToString("F1"));
        ExpectBmi(22.5);
        Set("HeightInchesBox", "bad");
        Expect("HeightCentimetersBox", "");
        Invoke(_bmi, "Calculate BMI");
        Until(() => Visible("ResultBar") && !Visible("ResultText"), "Expected a validation warning");
        Set("HeightInchesBox", "");
        Expect("HeightCentimetersBox", 152.4.ToString("F1"));
    }

    [Fact]
    public void ImperialCalculationUsesUnroundedMeasurements()
    {
        Set("WeightPoundsBox", 140.52.ToString("F2"));
        Set("HeightFeetBox", "5");
        Set("HeightInchesBox", "9");
        Expect("WeightKilogramsBox", 63.7.ToString("F1"));
        Expect("HeightCentimetersBox", 175.3.ToString("F1"));
        // Using the displayed values would incorrectly give 20.7.
        ExpectBmi(20.8);
    }

    [Fact]
    public void ZeroInputWarningDismissesAutomatically()
    {
        Set("WeightKilogramsBox", "0");
        Set("HeightCentimetersBox", "175");
        Invoke(_bmi, "Calculate BMI");
        Until(() => Visible("ResultBar"), "Missing validation bar");
        Assert.False(Visible("ResultText"));
        Until(() => !Visible("ResultBar"), "Validation bar did not close", 5);
    }

    [Fact]
    public void RolloverAndReopeningDoNotLeaveStaleValues()
    {
        Set("HeightCentimetersBox", 182.87.ToString("F2"));
        Expect("HeightFeetBox", "6");
        Expect("HeightInchesBox", 0d.ToString("F1"));
        CloseTool(_bmi);
        _bmi = OpenCalculator();
        Expect("HeightCentimetersBox", "");
        Expect("HeightFeetBox", "");
        Expect("HeightInchesBox", "");
    }
}
