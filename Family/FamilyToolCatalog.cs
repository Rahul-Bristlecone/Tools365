using Tools365.Pages;

namespace Tools365.Family;

public static class FamilyToolCatalog
{
    public static IReadOnlyList<ToolCard> GetCards() => new[]
    {
        new ToolCard("Fuel Cost Calculator", "Estimate the fuel cost for a journey."),
        new ToolCard("Electricity Cost Estimator", "Estimate electricity usage and running costs."),
        new ToolCard("Cooking Randomiser", "Pick a random cooking idea."),
        new ToolCard("Road Trip Calculator", "Estimate fuel, tolls and travel costs."),
        new ToolCard("Trip Packing Checklist", "Organise the items you need for a trip."),
        new ToolCard("Vaccination Tracker", "Track child vaccinations and upcoming doses using India's UIP schedule."),
        new ToolCard("Appliance Warranty Tracker", "Track appliance purchase dates, warranty expiry dates, and coverage status."),
        new ToolCard("Solar Panel Output Estimator", "Estimate energy output from solar panels."),
        new ToolCard("Nakshatra Calculator", "Calculate your Nakshatra."),
        new ToolCard("Vikram Samvat Converter", "Convert dates to and from Vikram Samvat.")
    };
}
