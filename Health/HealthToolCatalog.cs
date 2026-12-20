using Tools365.Pages;

namespace Tools365.Health;

public static class HealthToolCatalog
{
    public static IReadOnlyList<ToolCard> GetCards()
    {
        return new[]
        {
            new ToolCard("BMI Calculator", "Calculate your body mass index."),
            new ToolCard("Body Fat Calculator", "Estimate your body fat percentage."),
            new ToolCard("Ideal Weight Calculator", "Find a healthy target weight range."),
            new ToolCard("Ovulation | Period Tracker", "Estimate period dates, ovulation, and the fertile window.")
        };
    }
}
