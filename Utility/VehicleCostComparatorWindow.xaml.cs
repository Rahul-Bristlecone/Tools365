using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Globalization;

namespace Tools365.Utility;

public sealed partial class VehicleCostComparatorWindow : Window
{
    public VehicleCostComparatorWindow()
    {
        InitializeComponent();
        ToolWindowLayout.Initialize(this, 670, 560);
        foreach (var field in new[] { DistanceBox, PetrolEfficiencyBox, PetrolRateBox, PetrolOtherBox,
                                      EvEfficiencyBox, EvRateBox, EvOtherBox })
            field.TextChanged += Clear;
    }

    private void Calculate(object sender, RoutedEventArgs e)
    {
        static bool Read(TextBox box, out decimal value) =>
            decimal.TryParse(box.Text, NumberStyles.AllowDecimalPoint, CultureInfo.CurrentCulture, out value) && value >= 0;

        if (!Read(DistanceBox, out var distance) || distance < 0.01m ||
            !Read(PetrolEfficiencyBox, out var petrolEfficiency) || petrolEfficiency < 0.01m ||
            !Read(EvEfficiencyBox, out var evEfficiency) || evEfficiency < 0.01m ||
            !Read(PetrolRateBox, out var petrolRate) || !Read(EvRateBox, out var evRate) ||
            !Read(PetrolOtherBox, out var petrolOther) || !Read(EvOtherBox, out var evOther))
        {
            ValidationBar.Title = "Enter distance and efficiencies of at least 0.01, and non-negative rates and costs.";
            ValidationBar.ShowForAction();
            return;
        }

        var petrol = VehicleCost.Calculate(distance, petrolEfficiency, petrolRate, petrolOther);
        var ev = VehicleCost.Calculate(distance, evEfficiency, evRate, evOther);
        static string Money(decimal value) => value.ToString("C2", CultureInfo.GetCultureInfo("en-IN"));
        PetrolKmText.Text = Money(petrol.PerKm);
        PetrolMonthText.Text = Money(petrol.Monthly);
        PetrolYearText.Text = Money(petrol.Yearly);
        EvKmText.Text = Money(ev.PerKm);
        EvMonthText.Text = Money(ev.Monthly);
        EvYearText.Text = Money(ev.Yearly);

        decimal difference = petrol.Yearly - ev.Yearly;
        SavingsText.Text = difference == 0 ? "Both vehicles cost the same to run." :
            $"{(difference > 0 ? "EV" : "Petrol")} saves {Money(Math.Abs(difference))} per year";
        ValidationBar.IsOpen = false;
        ToolWindowLayout.ShowResults(ResultPanel);
    }

    private void Clear(object sender, TextChangedEventArgs e)
    {
        ResultPanel.Visibility = Visibility.Collapsed;
        ValidationBar.IsOpen = false;
    }
}
