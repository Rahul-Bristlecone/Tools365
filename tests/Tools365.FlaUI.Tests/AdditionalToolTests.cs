using FlaUI.Core.AutomationElements;
using Xunit;

namespace Tools365.FlaUI.Tests;

[Collection("Tools365 desktop")]
public sealed class AdditionalToolTests : DesktopTest
{
    private Window Open(string category, string title)
    {
        SelectCategory(category);
        Invoke(Main, title);
        return WindowNamed(title);
    }

    [Fact]
    public void GratuityUpdatesWithService()
    {
        var window = Open("Finance", "Gratuity Calculator");
        ById(window, "WagesBox").AsTextBox().Text = "26000";
        ById(window, "YearsBox").AsTextBox().Text = "5";
        ById(window, "MonthsBox").AsTextBox().Text = "7";
        Invoke(window, "Calculate gratuity");
        Assert.Contains("90,000.00", ById(window, "TotalText").Name);
        ById(window, "YearsBox").AsTextBox().Text = "2";
        Invoke(window, "Calculate gratuity");
        ById(window, "ValidationBar");
        Assert.Null(window.FindFirstDescendant(cf => cf.ByAutomationId("TotalText")));
    }

    [Fact]
    public void RoadTripSplitsCosts()
    {
        var window = Open("Family", "Road Trip Calculator");
        ById(window, "DistanceBox").AsTextBox().Text = "100";
        ById(window, "MileageBox").AsTextBox().Text = "10";
        ById(window, "PriceBox").AsTextBox().Text = "100";
        ById(window, "TollsBox").AsTextBox().Text = "100";
        ById(window, "PeopleBox").AsTextBox().Text = "2";
        ById(window, "RoundTrip").Patterns.Toggle.Pattern.Toggle();
        Invoke(window, "Calculate trip");
        Assert.Contains("2,100.00", ById(window, "TotalText").Name);
        Assert.Contains("1,050.00", ById(window, "DetailsText").Name);
    }

    [Fact]
    public void TextDifferencesAreVisible()
    {
        var window = Open("Utility", "Text Difference Checker");
        ById(window, "OriginalBox").AsTextBox().Text = "first";
        ById(window, "RevisedBox").AsTextBox().Text = "second";
        Invoke(window, "Compare text");
        var report = ById(window, "ReportText").Name;
        Assert.Contains("- first", report);
        Assert.Contains("+ second", report);
    }

    [Fact]
    public void GenerateResizeAndCompress()
    {
        var window = Open("Utility", "QR Code Generator");
        var png = Path.Combine(AppContext.BaseDirectory, $"qr-{Guid.NewGuid():N}.png");
        var jpeg = Path.ChangeExtension(png, ".jpg");
        try
        {
            ById(window, "InputBox").AsTextBox().Text = "https://example.com";
            Invoke(window, "Generate QR code");
            PickFile(window, "Save PNG", png);
            Until(() => File.Exists(png) && new FileInfo(png).Length > 100, "Missing QR file", 20);
            CloseTool(window);
            Invoke(Main, "Image Size Converter");
            window = WindowNamed("Image Size Converter");
            PickFile(window, "Choose image", png);
            ById(window, "WidthBox").AsTextBox().Text = "240";
            Until(() => ById(window, "HeightBox").AsTextBox().Text == "240", "Aspect ratio lost");
            Invoke(window, "Convert image");
            Assert.Contains("240 × 240", ById(window, "OutputText").Name);
            ById(window, "FormatBox").AsComboBox().Select(0);
            Invoke(window, "Convert image");
            PickFile(window, "Save copy", jpeg);
            Until(() => File.Exists(jpeg) && new FileInfo(jpeg).Length > 100, "Missing JPEG file", 20);
            var bytes = File.ReadAllBytes(jpeg);
            Assert.True(bytes[0] == 0xff && bytes[1] == 0xd8);
        }
        finally
        {
            foreach (var dialog in window.ModalWindows.Where(d => d.IsEnabled))
                dialog.Close();
            File.Delete(png);
            File.Delete(jpeg);
        }
    }
}
