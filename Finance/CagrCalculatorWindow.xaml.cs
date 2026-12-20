using Microsoft.UI.Xaml;

namespace Tools365.Finance;

public sealed partial class CagrCalculatorWindow : Window
{
    private readonly FinanceResults _results;

    public CagrCalculatorWindow()
    {
        InitializeComponent();
        ToolWindowLayout.Initialize(this, 520, 520);

        if (AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
        {
            presenter.IsResizable = false;
        }
        _results = new(Breakdown, ResultBar, InitialValueBox, FinalValueBox, YearsBox);
    }

    private void CalculateButton_Click(object sender, RoutedEventArgs e)
    {
        if (!double.TryParse(InitialValueBox.Text, out var initialValue) || !double.IsFinite(initialValue) || initialValue <= 0)
        {
            _results.Warn("Enter a valid initial value", "Initial value must be greater than zero.");
            return;
        }

        if (!double.TryParse(FinalValueBox.Text, out var finalValue) || !double.IsFinite(finalValue) || finalValue <= 0)
        {
            _results.Warn("Enter a valid final value", "Final value must be greater than zero.");
            return;
        }

        if (!double.TryParse(YearsBox.Text, out var years) || !double.IsFinite(years) || years <= 0)
        {
            _results.Warn("Enter a valid period", "Years must be greater than zero.");
            return;
        }

        var cagr = Math.Pow(finalValue / initialValue, 1.0 / years) - 1.0;
        var cagrPercent = cagr * 100;
        if (!double.IsFinite(cagrPercent))
        {
            _results.Warn("Result outside range", "Check your values and investment period.");
            return;
        }

        InitialText.Text = $"₹{initialValue:N2}";
        FinalText.Text = $"₹{finalValue:N2}";
        PeriodText.Text = years == 1 ? "1 year" : $"{years} years";
        CagrText.Text = $"{cagrPercent:F2}%";
        _results.Show("CAGR calculated");
    }
}
