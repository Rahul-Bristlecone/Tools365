using Tools365.Pages;
using Xunit;

namespace Tools365.Tests;

public sealed class CardPreferencesTests
{
    [Fact]
    public void CatalogCapitalizationPreservesStarOrderAndPinPositions()
    {
        var cards = new CardPreferences();
        cards.Stars.AddRange(["YAML / JSON converter", "Age calculator", "BMI Calculator"]);
        cards.Pins["Age calculator"] = new(-100, 200);
        cards.Pins["PO generator"] = null;
        cards.MatchCatalogTitles(["Age Calculator", "BMI Calculator", "PO Generator", "YAML / JSON Converter"]);

        Assert.Equal(["YAML / JSON Converter", "Age Calculator", "BMI Calculator"], cards.Stars);
        Assert.Equal(new DesktopPosition(-100, 200), cards.Pins["Age Calculator"]);
        Assert.Null(cards.Pins["PO Generator"]);
        Assert.Equal(2, cards.Pins.Count);
    }

    [Theory]
    [InlineData("Base price calculator", "GST Calculator")]
    [InlineData("Base price calculator", "GST Calculator", "GST Calculator")]
    [InlineData("Base price calculator", "GST Calculator", "GST calculator")]
    [InlineData("Format Validator - GST, PAN, AADHAR", "Format Validator - Documents")]
    [InlineData("Vaccination Reminder (India)", "Vaccination Tracker")]
    public void RenamedCardsKeepStarsAndDesktopPositions(string previous, string current, string? pinned = null)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.json");
        try
        {
            var data = new CardPreferences();
            data.Stars.Add(previous);
            data.Pins.Add(previous, new(100, 200));
            if (pinned != null)
            {
                data.Stars.Add(pinned);
                data.Pins.Add(pinned, new(300, 400));
            }
            data.Save(path);
            var updated = CardPreferences.Load(path);
            Assert.Equal(current, Assert.Single(updated.Stars));
            Assert.Single(updated.Pins);
            Assert.Equal(pinned != null ? new DesktopPosition(300, 400) : new DesktopPosition(100, 200),
                updated.Pins[current]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void SavesOrderedStarsAndDesktopCoordinatesIndependently()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.json");
        try
        {
            var cards = CardPreferences.Load(path);
            Assert.True(cards.StartOnHome);
            Assert.False(cards.UseAcrylic);
            Assert.Equal(ThemePreference.System, cards.Theme);
            cards.Theme = ThemePreference.Dark;
            cards.UseAcrylic = true;
            cards.StartOnHome = false;
            Assert.Empty(cards.Stars);
            Assert.Empty(cards.Pins);
            cards.Stars.AddRange(["YAML / JSON Converter", "Age Calculator"]);
            cards.Pins["BMI Calculator"] = new(-1250, 42);
            cards.Save(path);

            var restored = CardPreferences.Load(path);
            Assert.False(restored.StartOnHome);
            Assert.True(restored.UseAcrylic);
            Assert.Equal(ThemePreference.Dark, restored.Theme);
            Assert.Equal(cards.Stars, restored.Stars);
            Assert.Equal(new DesktopPosition(-1250, 42), restored.Pins["BMI Calculator"]);
            restored.Pins.Clear();
            restored.Save(path);
            Assert.Empty(CardPreferences.Load(path).Pins);
            Assert.Equal(cards.Stars, CardPreferences.Load(path).Stars);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
