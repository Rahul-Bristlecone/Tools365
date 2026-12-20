using Xunit;

namespace Tools365.FlaUI.Tests;

[Collection("Tools365 desktop")]
public sealed class HomeTests : DesktopTest
{
    [Fact]
    public void HomeCombinesCategoriesAndRemembersStars()
    {
        SelectCategory("Utility");
        Invoke(Main, "Add Age Calculator to Home");
        SelectCategory("Health");
        Invoke(Main, "Add BMI Calculator to Home");
        RestartAfterClosingTools();
        Invoke(Main, "Remove Age Calculator from Home");
        Invoke(Main, "BMI Calculator");
        CloseTool(WindowNamed("BMI Calculator"));
        Invoke(Main, "Remove BMI Calculator from Home");
        Until(() => Main.FindFirstDescendant(cf => cf.ByName("Star a tool in any category to see it here.")) != null,
            "Home did not show its empty state");
        SelectCategory("Utility");
        Until(() => Main.FindFirstDescendant(cf => cf.ByName("Add Age Calculator to Home")) != null,
            "Category did not reflect the change on Home");
    }

    [Fact]
    public void DesktopCardRestoresAndOpensAfterLauncherCloses()
    {
        SelectCategory("Utility");
        Invoke(Main, "Pin Age Calculator to desktop");
        const string title = "Tools365 - Age Calculator";
        var original = WindowNamed(title);
        original.Patterns.Transform.Pattern.Move(150, 180);
        Until(() => original.BoundingRectangle.Left < 200, "Desktop card did not move");
        var location = original.BoundingRectangle.Location;
        CloseTool(original);
        RestartAfterClosingTools();
        var widget = WindowNamed(title);
        Until(() => widget.BoundingRectangle.Location == location, "Desktop position was not restored");
        CloseTool(Main);
        Invoke(widget, "Open");
        CloseTool(WindowNamed("Age Calculator"));
        Invoke(widget, "Unpin");
        WaitForExit();
    }

    [Fact]
    public void RelaunchReusesThePinnedCard()
    {
        SelectCategory("Utility");
        Invoke(Main, "Add Age Calculator to Home");
        SelectCategory("Home");
        Invoke(Main, "Pin Age Calculator to desktop");
        var widget = WindowNamed("Tools365 - Age Calculator");
        CloseTool(Main);
        ReopenLauncher();
        Invoke(Main, "Unpin Age Calculator from desktop");
        Until(() => !widget.IsAvailable, "Original desktop card stayed open");
    }

    [Fact]
    public void UnpinInWidgetUpdatesOriginalCard()
    {
        SelectCategory("Health");
        Invoke(Main, "Pin BMI Calculator to desktop");
        var widget = WindowNamed("Tools365 - BMI Calculator");
        Invoke(widget, "Unpin");
        Until(() => Main.FindFirstDescendant(cf => cf.ByName("Pin BMI Calculator to desktop")) != null,
            "The pin button did not reset");
    }
}
