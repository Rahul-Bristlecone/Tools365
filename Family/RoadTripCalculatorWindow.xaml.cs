using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Globalization;

namespace Tools365.Family;

public sealed partial class RoadTripCalculatorWindow : Window
{
    public RoadTripCalculatorWindow()
    {
        InitializeComponent();
        ToolWindowLayout.Initialize(this, 650, 560);
    }

    private void Calculate(object sender, RoutedEventArgs e)
    {
        static bool Read(TextBox box, out decimal amount) =>
            decimal.TryParse(box.Text, NumberStyles.AllowDecimalPoint, null, out amount) && amount >= 0;

        if (!Read(DistanceBox, out var distance) || distance == 0 || !Read(MileageBox, out var mileage) || mileage < 0.01m ||
            !Read(PriceBox, out var price) || !Read(TollsBox, out var tolls) || !Read(OtherBox, out var other) ||
            !int.TryParse(PeopleBox.Text, out var people) || people < 1)
        {
            ValidationBar.Title = "Enter a positive distance, mileage of at least 0.01, non-negative costs and a whole traveller count of at least one.";
            ValidationBar.ShowForAction();
            return;
        }

        ValidationBar.IsOpen = false;
        var trip = RoadTrip.Estimate(distance, mileage, price, tolls, other, people, RoundTrip.IsChecked == true);
        var india = CultureInfo.GetCultureInfo("en-IN");
        TotalText.Text = $"Trip total   {trip.Total.ToString("C2", india)}";
        DetailsText.Text = $"{trip.Distance:N2} km   •   {trip.Litres:N2} L\nFuel   {trip.Fuel.ToString("C2", india)}\nTolls and other expenses   {trip.Extras.ToString("C2", india)}\nPer traveller   {trip.PerPerson.ToString("C2", india)}";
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
