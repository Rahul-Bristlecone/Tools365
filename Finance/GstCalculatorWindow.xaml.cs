using Microsoft.UI.Xaml;

namespace Tools365.Finance;

public sealed partial class GstCalculatorWindow : Window
{
    private readonly FinanceResults _results;

    public GstCalculatorWindow()
    {
        InitializeComponent();
        ToolWindowLayout.Initialize(this, 520, 530);
        if (AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
            presenter.IsResizable = false;

        RateBox.Text = "18";
        _results = new(Breakdown, ResultBar, AmountBox, RateBox);
        ModeBox.SelectionChanged += (_, _) => _results.Clear();
    }

    private void CalculateButton_Click(object sender, RoutedEventArgs e)
    {
        if (!decimal.TryParse(AmountBox.Text, out var amount) || amount < 0 || amount != decimal.Round(amount, 2))
        {
            _results.Warn("Enter a valid amount", "Use a non-negative amount with up to two decimal places.");
            return;
        }

        if (!decimal.TryParse(RateBox.Text, out var rate) || rate < 0)
        {
            _results.Warn("Enter a valid GST rate", "GST rate must be zero or greater.");
            return;
        }

        try
        {
            var (basePrice, tax) = ModeBox.SelectedIndex == 1
                ? BasePriceCalculation.Calculate(amount, rate)
                : (amount, decimal.Round(amount * (rate / 100m), 2, MidpointRounding.AwayFromZero));
            BasePriceText.Text = $"₹{basePrice:N2}";
            TaxLabel.Text = $"GST at {rate:G29}%";
            TaxText.Text = $"₹{tax:N2}";
            TotalText.Text = $"₹{basePrice + tax:N2}";
            _results.Show("GST calculated");
        }
        catch (OverflowException)
        {
            _results.Warn("Amount too large", "Reduce the amount or GST rate.");
        }
    }
}
