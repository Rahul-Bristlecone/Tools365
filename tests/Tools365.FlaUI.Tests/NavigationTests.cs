using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using Xunit;

namespace Tools365.FlaUI.Tests;

[Collection("Tools365 desktop")]
public sealed class NavigationTests : DesktopTest
{
    [Fact]
    public async Task SelectionPreservesPillBounds()
    {
        Main.Patterns.Transform.Pattern.Resize(1640, 720);
        var technology = ById(Main, "TechnologyButton");
        ById(Main, "GlobalSearchBox");
        var bounds = technology.BoundingRectangle;
        SelectCategory("Technology");
        Until(() => Main.FindFirstDescendant(cf => cf.ByName("Kubernetes Resource Calculator")) != null,
            "Technology did not open");
        // Compare the settled controls after the selection and entrance animations.
        await Task.Delay(350, TestContext.Current.CancellationToken);
        Assert.Equal(bounds, technology.BoundingRectangle);
    }

    private static readonly Dictionary<string, string[]> Cards = new()
    {
        ["Family"] = [
            "Fuel Cost Calculator", "Electricity Cost Estimator", "Cooking Randomiser",
            "Road Trip Calculator", "Trip Packing Checklist", "Vaccination Tracker",
            "Appliance Warranty Tracker", "Solar Panel Output Estimator",
            "Nakshatra Calculator", "Vikram Samvat Converter"
        ],
        ["Health"] = ["BMI Calculator", "Body Fat Calculator", "Ideal Weight Calculator", "Ovulation | Period Tracker"],
        ["Finance"] = ["CAGR Calculator", "EPF Calculator", "Gratuity Calculator", "GST Calculator"],
        ["Utility"] = [
            "Age Calculator", "Room Area & Volume Calculator", "Subscription Tracker", "Petrol vs EV Cost Comparator",
            "Text Difference Checker", "QR Code Generator", "Image Size Converter"
        ],
        ["Education"] = [
            "GPA Calculator", "Units Converter", "Radix (Base) Converter", "Indian History Timeline",
            "NEET Score Calculator", "ISRO And Space Mission Timeline"
        ],
        ["Technology"] = [
            "YAML / JSON Converter", "Cron Expression Generator", "DB Connection String Generator",
            "API Response Time Calculator", "CURL Generator", "TLS Certificate Generator", "JWT Decoder",
            "SSL Certificate Checker", "CIDR Calculator", "Kubernetes Resource Calculator"
        ],
        ["Business"] = [
            "Serial Number Generator", "Product SKU Generator", "CNC Feed And Speed Calculator",
            "PO Generator", "Quotation Maker", "Invoice Maker", "Format Validator - Documents"
        ]
    };

    [Theory]
    [InlineData("Family")]
    [InlineData("Health")]
    [InlineData("Finance")]
    [InlineData("Utility")]
    [InlineData("Education")]
    [InlineData("Technology")]
    [InlineData("Business")]
    public void EachCardOpensItsOwnWindowAndCloses(string category)
    {
        SelectCategory(category);
        var names = Cards[category];
        Until(() => Main.FindAllDescendants(cf => cf.ByControlType(ControlType.Button)
            .And(cf.ByAutomationId("StarButton"))).Length == names.Length,
            $"Unexpected card count for {category}");
        foreach (var name in names)
        {
            var title = name switch
            {
                "Kubernetes Resource Calculator" => "Kubernetes Capacity Planner",
                _ => name
            };
            Invoke(Main, name);
            var window = WindowNamed(title);
            Until(() => window.FindFirstDescendant(cf => cf.ByControlType(ControlType.Text)) != null,
                $"No rendered content for {name}");
            CloseTool(window);
        }
    }

    [Fact]
    public void BackdropSelectionSurvivesRestartAndCanBeChangedWithAToolOpen()
    {
        SelectCategory("Utility");
        Invoke(Main, "Age Calculator");
        var tool = WindowNamed("Age Calculator");
        Main.Focus();
        Invoke(Main, "Settings");
        Assert.True(ById(Main, "MicaOption").Patterns.SelectionItem.Pattern.IsSelected.Value);
        Assert.True(ById(Main, "SystemOption").Patterns.SelectionItem.Pattern.IsSelected.Value);
        var dark = ById(Main, "DarkOption").Patterns.SelectionItem.Pattern;
        dark.Select();
        Until(() => dark.IsSelected.Value, "Dark was not selected");
        var acrylic = ById(Main, "AcrylicOption").Patterns.SelectionItem.Pattern;
        acrylic.Select();
        Until(() => acrylic.IsSelected.Value, "Acrylic was not selected");
        CloseTool(tool);
        RestartAfterClosingTools();

        SelectCategory("Utility");
        Invoke(Main, "Age Calculator");
        tool = WindowNamed("Age Calculator");
        Main.Focus();
        Invoke(Main, "Settings");
        Assert.True(ById(Main, "AcrylicOption").Patterns.SelectionItem.Pattern.IsSelected.Value);
        Assert.True(ById(Main, "DarkOption").Patterns.SelectionItem.Pattern.IsSelected.Value);
        var light = ById(Main, "LightOption").Patterns.SelectionItem.Pattern;
        light.Select();
        Until(() => light.IsSelected.Value, "Light was not selected");
        var mica = ById(Main, "MicaOption").Patterns.SelectionItem.Pattern;
        mica.Select();
        Until(() => mica.IsSelected.Value, "Mica was not selected");
        CloseTool(tool);
    }

    [Fact]
    public void NavigationKeepsActionsOnOneRowWhenResized()
    {
        Main.Patterns.Transform.Pattern.Resize(1640, 720);
        var fullSearch = ById(Main, "GlobalSearchBox");
        var business = ById(Main, "BusinessButton");
        var settings = ById(Main, "SettingsButton");
        Until(() => business.BoundingRectangle.Right < fullSearch.BoundingRectangle.Left &&
                    fullSearch.BoundingRectangle.Height == settings.BoundingRectangle.Height &&
                    fullSearch.BoundingRectangle.Top == settings.BoundingRectangle.Top &&
                    fullSearch.BoundingRectangle.Right < settings.BoundingRectangle.Left &&
                    Math.Abs(business.BoundingRectangle.Top - settings.BoundingRectangle.Top) < 8,
            "Wide navigation did not leave space between categories, search and settings");

        Main.Patterns.Transform.Pattern.Resize(720, 640);
        var home = ById(Main, "HomeButton");
        var family = ById(Main, "FamilyButton");
        var search = ById(Main, "CompactSearchButton");
        Until(() => home.BoundingRectangle.Right < family.BoundingRectangle.Left &&
                    family.BoundingRectangle.Right < search.BoundingRectangle.Left &&
                    search.BoundingRectangle.Right < settings.BoundingRectangle.Left &&
                    settings.BoundingRectangle.Right <= Main.BoundingRectangle.Right &&
                    Math.Abs(home.BoundingRectangle.Top - settings.BoundingRectangle.Top) < 8 &&
                    Math.Abs(search.BoundingRectangle.Top - family.BoundingRectangle.Top) < 8,
            "The compact navigation controls overlapped or wrapped");

        Invoke(Main, "Settings");
        ById(Main, "StartOnHomeBox");
    }

    [Fact]
    public void RepeatedSearchFiltersCardsAndPreservesTheirActions()
    {
        Main.Patterns.Transform.Pattern.Resize(1640, 720);
        SelectCategory("Health");
        var search = ById(Main, "GlobalSearchBox").AsTextBox();
        bool HasCard(string title) => Main.FindFirstDescendant(cf =>
            cf.ByControlType(ControlType.Button).And(cf.ByName(title))) != null;
        int CardCount() => Main.FindAllDescendants(cf => cf.ByAutomationId("StarButton")).Length;

        search.Text = "calculator";
        Until(() => HasCard("GST Calculator") && HasCard("CNC Feed And Speed Calculator"), "Missing cross-category results");
        int calculators = CardCount();
        search.Text = "  QR CODE  ";
        Until(() => HasCard("QR Code Generator") && CardCount() == 1, "Previous matches remained visible");
        Invoke(Main, "Add QR Code Generator to Home");
        search.Text = "no-such-tool";
        Until(() => CardCount() == 0 && Main.FindFirstDescendant(cf => cf.ByName("No matching tools found.")) != null,
            "Empty search left active cards");
        search.Text = "calculator";
        Until(() => HasCard("GST Calculator") && CardCount() == calculators, "Repeated search lost or duplicated cards");
        search.Text = "qr code";
        Until(() => HasCard("Remove QR Code Generator from Home") && CardCount() == 1, "Star state was lost");
        Invoke(Main, "QR Code Generator");
        CloseTool(WindowNamed("QR Code Generator"));
        Invoke(Main, "Back");
        Until(() => search.Text.Length == 0 && HasCard("BMI Calculator") && !HasCard("QR Code Generator"),
            "Back did not restore the selected category");
        SelectCategory("Home");
        Until(() => HasCard("QR Code Generator") && CardCount() == 1, "Home did not reflect the search action");
    }

    [Fact]
    public void SearchKeepsLatestQueryAcrossWindowSizesAndPillChanges()
    {
        Main.Patterns.Transform.Pattern.Resize(1640, 720);
        var search = ById(Main, "GlobalSearchBox").AsTextBox();
        search.Text = "a";
        search.Text = "hpa calculator";
        Until(() => Main.FindFirstDescendant(cf => cf.ByName("Kubernetes Resource Calculator")) != null &&
                    Main.FindAllDescendants(cf => cf.ByAutomationId("StarButton")).Length == 1,
            "A previous query overwrote the subtool search");
        Main.Patterns.Transform.Pattern.Resize(720, 640);
        ById(Main, "CompactSearchButton").Patterns.Invoke.Pattern.Invoke();
        var compact = ById(Main, "CompactSearchBox").AsTextBox();
        Assert.Equal("hpa calculator", compact.Text);
        compact.Text = "qr code";
        Until(() => Main.FindFirstDescendant(cf => cf.ByName("QR Code Generator")) != null,
            "Compact search did not update results");
        Main.Patterns.Transform.Pattern.Resize(1640, 720);
        search = ById(Main, "GlobalSearchBox").AsTextBox();
        Assert.Equal("qr code", search.Text);
        search.Text = "a";
        SelectCategory("Finance");
        Until(() => search.Text.Length == 0 && Main.FindFirstDescendant(cf => cf.ByName("GST Calculator")) != null &&
                    Main.FindAllDescendants(cf => cf.ByAutomationId("StarButton")).Length == Cards["Finance"].Length,
            "Changing category did not cancel the pending search");
    }

    [Fact]
    public void BackRestoresPreviousCategoryAfterRepeatedSwitches()
    {
        foreach (var category in new[] { "Finance", "Technology", "Family", "Finance", "Utility" })
            SelectCategory(category);
        Invoke(Main, "Back");
        Invoke(Main, "GST Calculator");
        WindowNamed("GST Calculator");
    }

    [Fact]
    public void KubernetesChildrenAppearInsidePlannerOnly()
    {
        SelectCategory("Technology");
        string[] titles = [
            "Pod Resource Recommendation", "Cluster Capacity Calculator", "HPA Calculator",
            "EKS Cost Calculator", "Kubernetes Deployment Planner"
        ];
        foreach (var title in titles)
            Assert.Null(Main.FindFirstDescendant(cf => cf.ByName(title)));
        Invoke(Main, "Kubernetes Resource Calculator");
        var window = WindowNamed("Kubernetes Capacity Planner");
        foreach (var title in titles)
            Until(() => window.FindFirstDescendant(cf => cf.ByName(title)) != null, $"Missing {title}");
        Until(() => ById(window, "CopyYamlButton").IsEnabled, "Capacity calculation did not complete");
    }
}
