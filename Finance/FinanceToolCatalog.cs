using Tools365.Pages;

namespace Tools365.Finance;

public static class FinanceToolCatalog
{
    public static IReadOnlyList<ToolCard> GetCards()
    {
        return new[]
        {
            new ToolCard("CAGR Calculator", "Calculate the compound annual growth rate of an investment."),
            new ToolCard("EPF Calculator", "Estimate employee provident fund contributions and maturity value."),
            new ToolCard("Gratuity Calculator", "Estimate gratuity from monthly wages and length of service in India."),
            new ToolCard("GST Calculator", "Add GST to a base price or find the base price and GST in an inclusive total.")
        };
    }
}
