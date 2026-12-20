using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Globalization;

namespace Tools365.Finance;

public sealed partial class GratuityCalculatorWindow : Window
{
    public GratuityCalculatorWindow()
    {
        InitializeComponent();
        ToolWindowLayout.Initialize(this, 710, 560);
    }

    private void Calculate(object sender, RoutedEventArgs e)
    {
        if (!decimal.TryParse(WagesBox.Text, NumberStyles.AllowDecimalPoint, null, out var wages) || wages <= 0 ||
            !int.TryParse(YearsBox.Text, out var years) || years is < 0 or > 100 ||
            !int.TryParse(MonthsBox.Text, out var months) || months is < 0 or > 11)
        {
            ValidationBar.Title = "Enter positive wages, 0–100 whole years and 0–11 extra months.";
            ValidationBar.ShowForAction();
            return;
        }
        if (years < 5)
        {
            ValidationBar.Title = "This estimate requires five completed years. Special eligibility rules may apply.";
            ValidationBar.ShowForAction();
            return;
        }
        ValidationBar.IsOpen = false;
        var estimate = Gratuity.Estimate(wages, years, months);
        var india = CultureInfo.GetCultureInfo("en-IN");
        TotalText.Text = $"Estimated gratuity   {estimate.Payable.ToString("C2", india)}";
        DetailsText.Text = $"{wages.ToString("C2", india)} × 15 / 26 × {estimate.ServiceYears} years = {estimate.Gross.ToString("C2", india)}"
            + (estimate.Payable < estimate.Gross ? "\nThe ₹20 lakh ceiling applies." : "");
        ToolWindowLayout.ShowResults(ResultPanel);
    }

    private void Changed(object sender, RoutedEventArgs e)
    {
        if (ResultPanel != null)
        {
            ResultPanel.Visibility = Visibility.Collapsed;
            ValidationBar.IsOpen = false;
        }
    }
}
