using Microsoft.UI.Xaml;

namespace Tools365.Finance;

public sealed partial class EpfCalculatorWindow : Window
{
    private readonly FinanceResults _results;

    public EpfCalculatorWindow()
    {
        InitializeComponent();
        ToolWindowLayout.Initialize(this, 560, 570);

        if (AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
        {
            presenter.IsResizable = false;
        }

        EmployeeContributionBox.Text = "12";
        EmployerContributionBox.Text = "12";
        AnnualReturnBox.Text = "8.5";
        _results = new(Breakdown, ResultBar, MonthlySalaryBox, YearsBox, EmployeeContributionBox, EmployerContributionBox, AnnualReturnBox);
    }

    private void CalculateButton_Click(object sender, RoutedEventArgs e)
    {
        if (!double.TryParse(MonthlySalaryBox.Text, out var monthlySalary) || !double.IsFinite(monthlySalary) || monthlySalary <= 0)
        {
            _results.Warn("Enter a valid monthly salary", "Monthly salary must be greater than zero.");
            return;
        }

        if (!double.TryParse(YearsBox.Text, out var years) || !double.IsFinite(years) || years <= 0)
        {
            _results.Warn("Enter a valid tenure", "Years must be greater than zero.");
            return;
        }

        if (!double.TryParse(EmployeeContributionBox.Text, out var employeeRate) || !double.IsFinite(employeeRate) || employeeRate < 0)
        {
            _results.Warn("Enter a valid employee rate", "Rate must be zero or greater.");
            return;
        }

        if (!double.TryParse(EmployerContributionBox.Text, out var employerRate) || !double.IsFinite(employerRate) || employerRate < 0)
        {
            _results.Warn("Enter a valid employer rate", "Rate must be zero or greater.");
            return;
        }

        if (!double.TryParse(AnnualReturnBox.Text, out var annualReturn) || !double.IsFinite(annualReturn) || annualReturn < 0)
        {
            _results.Warn("Enter a valid annual return", "Annual return must be zero or greater.");
            return;
        }

        var employeeMonthly = monthlySalary * employeeRate / 100.0;
        var employerMonthly = monthlySalary * employerRate / 100.0;
        var totalMonthly = employeeMonthly + employerMonthly;
        var months = years * 12;
        var monthlyRate = annualReturn / 12.0 / 100.0;

        var maturity = 0.0;
        if (monthlyRate > 0)
        {
            maturity = totalMonthly * ((Math.Pow(1 + monthlyRate, months) - 1) / monthlyRate) * (1 + monthlyRate);
        }
        else
        {
            maturity = totalMonthly * months;
        }

        var totalContribution = totalMonthly * months;
        if (!double.IsFinite(maturity) || !double.IsFinite(totalContribution))
        {
            _results.Warn("Result outside range", "Check the salary, rates and tenure.");
            return;
        }

        EmployeeText.Text = $"₹{employeeMonthly:N2}";
        EmployerText.Text = $"₹{employerMonthly:N2}";
        MonthlyText.Text = $"₹{totalMonthly:N2}";
        ContributedText.Text = $"₹{totalContribution:N2}";
        EarningsText.Text = $"₹{maturity - totalContribution:N2}";
        CorpusText.Text = $"₹{maturity:N2}";
        _results.Show("EPF calculated");
    }
}
