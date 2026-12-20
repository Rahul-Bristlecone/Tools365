using Tools365.Pages;

namespace Tools365.Utility;

public static class UtilityToolCatalog
{
    public static IReadOnlyList<ToolCard> GetCards()
    {
        return new[]
        {
            new ToolCard("Age Calculator", "Calculate your age from your date of birth."),
            new ToolCard("Room Area & Volume Calculator", "Calculate the area and volume of a room."),
            new ToolCard("Subscription Tracker", "Track recurring subscriptions, renewal dates, auto-renewal, and monthly costs."),
            new ToolCard("Petrol vs EV Cost Comparator", "Compare fuel, charging and other running costs per kilometre, month and year."),
            new ToolCard("Text Difference Checker", "Compare two texts and highlight added and removed lines."),
            new ToolCard("QR Code Generator", "Generate QR codes for text or links and save them as PNG images."),
            new ToolCard("Image Size Converter", "Resize or compress images and save a JPEG or PNG copy.")
        };
    }
}
