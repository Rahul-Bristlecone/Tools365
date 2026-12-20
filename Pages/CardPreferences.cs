using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tools365.Pages;

internal sealed record DesktopPosition(int X, int Y);
internal enum ThemePreference { System, Light, Dark }

internal sealed class CardPreferences
{
    public bool StartOnHome { get; set; } = true;
    public bool UseAcrylic { get; set; }
    public ThemePreference Theme { get; set; }
    public List<string> Stars { get; init; } = [];
    public Dictionary<string, DesktopPosition?> Pins { get; init; } = [];

    public static CardPreferences Load(string path)
    {
        if (!File.Exists(path))
            return new();

        var data = JsonSerializer.Deserialize(File.ReadAllText(path), CardJsonContext.Default.CardPreferences);
        if (data?.Stars is null || data.Pins is null)
            throw new JsonException("Invalid card preferences.");
        // Keep the existing GST pin when both finance tools were pinned.
        data.RenameCard("GST calculator", "GST Calculator");
        data.RenameCard("Base price calculator", "GST Calculator");
        data.RenameCard("Format Validator - GST, PAN, AADHAR", "Format Validator - Documents");
        data.RenameCard("Vaccination Reminder (India)", "Vaccination Tracker");
        return data;
    }

    public void MatchCatalogTitles(IEnumerable<string> titles)
    {
        var catalog = titles.ToDictionary(title => title, StringComparer.OrdinalIgnoreCase);
        foreach (var saved in Stars.Union(Pins.Keys).ToArray())
        {
            if (catalog.TryGetValue(saved, out var current) && saved != current)
                RenameCard(saved, current);
        }
    }

    private void RenameCard(string legacy, string current)
    {
        int index = Stars.IndexOf(legacy);
        if (index >= 0)
        {
            Stars.RemoveAll(title => title == legacy);
            if (!Stars.Contains(current))
                Stars.Insert(index, current);
        }
        if (Pins.Remove(legacy, out var position))
            Pins.TryAdd(current, position);
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(this, CardJsonContext.Default.CardPreferences));
        File.Move(temp, path, overwrite: true);
    }
}

[JsonSerializable(typeof(CardPreferences))]
internal sealed partial class CardJsonContext : JsonSerializerContext { }
