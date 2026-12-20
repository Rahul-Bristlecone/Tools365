using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Globalization;

namespace Tools365.Health;

public sealed partial class BmiCalculatorWindow : Window
{
    private bool _isSynchronizing;
    private double? _kilograms;
    private double? _centimeters;

    public BmiCalculatorWindow()
    {
        InitializeComponent();

        // TextChanging runs synchronously, so paired writes stay inside the guard.
        WeightKilogramsBox.TextChanging += MeasurementChanging;
        WeightPoundsBox.TextChanging += MeasurementChanging;
        HeightCentimetersBox.TextChanging += MeasurementChanging;
        HeightFeetBox.TextChanging += MeasurementChanging;
        HeightInchesBox.TextChanging += MeasurementChanging;
        ToolWindowLayout.Initialize(this, 520, 620);

        if (AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
        {
            presenter.IsResizable = false;
        }
    }

    private void MeasurementChanging(TextBox sender, TextBoxTextChangingEventArgs args)
    {
        if (_isSynchronizing)
            return;

        _isSynchronizing = true;
        try
        {
            ResultBar.IsOpen = false;
            ResultText.Visibility = Visibility.Collapsed;

            // Never replace the user's own text or feed the rounded display back into BMI.
            if (sender == WeightKilogramsBox)
            {
                _kilograms = BmiMeasurements.Parse(sender.Text);
                WeightPoundsBox.Text = Format(BmiMeasurements.ToPounds(_kilograms));
            }
            else if (sender == WeightPoundsBox)
            {
                _kilograms = BmiMeasurements.ToKilograms(BmiMeasurements.Parse(sender.Text));
                WeightKilogramsBox.Text = Format(_kilograms);
            }
            else if (sender == HeightCentimetersBox)
            {
                _centimeters = BmiMeasurements.Parse(sender.Text);
                if (_centimeters is double cm)
                {
                    var (feet, inches) = BmiMeasurements.ToImperial(cm);
                    HeightFeetBox.Text = feet.ToString("0", CultureInfo.CurrentCulture);
                    HeightInchesBox.Text = Format(inches);
                }
                else
                {
                    HeightFeetBox.Text = string.Empty;
                    HeightInchesBox.Text = string.Empty;
                }
            }
            else
            {
                _centimeters = BmiMeasurements.ToCentimeters(HeightFeetBox.Text, HeightInchesBox.Text);
                HeightCentimetersBox.Text = Format(_centimeters);
            }
        }
        finally
        {
            _isSynchronizing = false;
        }
    }

    private static string Format(double? value) =>
        value is double number && double.IsFinite(number)
            ? number.ToString("0.0", CultureInfo.CurrentCulture)
            : string.Empty;

    private void CalculateButton_Click(object sender, RoutedEventArgs e)
    {
        if (_kilograms is not double kg || _centimeters is not double cm ||
            kg <= 0 || cm <= 0 || !double.IsFinite(cm))
        {
            ShowNotification(
                "Enter valid measurements",
                "Enter a positive weight in kilograms or pounds and a height in centimeters or feet and inches.",
                InfoBarSeverity.Warning);
            return;
        }

        if (BmiMeasurements.Calculate(kg, cm) is not double bmi)
        {
            ShowNotification("Check the measurements", "The values are outside the supported range.", InfoBarSeverity.Warning);
            return;
        }

        ShowNotification($"BMI: {bmi:0.0}", GetCategory(bmi), InfoBarSeverity.Success);
    }

    private void ShowNotification(string title, string message, InfoBarSeverity severity)
    {
        ResultText.Text = severity == InfoBarSeverity.Success ? $"{title}\n{message}" : string.Empty;
        ResultText.Visibility = severity == InfoBarSeverity.Success ? Visibility.Visible : Visibility.Collapsed;
        ResultBar.Title = title;
        ResultBar.Message = message;
        ResultBar.Severity = severity;
        ResultBar.ShowForAction();
    }

    private static string GetCategory(double bmi)
    {
        return bmi switch
        {
            < 18.5 => "Below the typical healthy range.",
            < 25 => "Within the typical healthy range.",
            < 30 => "Above the typical healthy range.",
            _ => "In the obesity range by standard BMI categories."
        };
    }
}
