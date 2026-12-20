using Windows.UI;

namespace Tools365;

public static class CategoryColorPalette
{
    public static Color GetColor(string category) => category switch
    {
        "Home" => Color.FromArgb(255, 0x36, 0x53, 0x73),
        "Family" => Color.FromArgb(255, 0x58, 0x7A, 0x84),
        "Health" => Color.FromArgb(255, 0xB2, 0x59, 0x62),
        "Finance" => Color.FromArgb(255, 0x64, 0x73, 0xA0),
        "Utility" => Color.FromArgb(255, 0xA8, 0x6D, 0x2D),
        "Education" => Color.FromArgb(255, 0x7D, 0x6D, 0x98),
        "Technology" => Color.FromArgb(255, 0x51, 0x80, 0x59),
        "Business" => Color.FromArgb(255, 92, 104, 120),
        _ => Color.FromArgb(255, 128, 0, 32)
    };

    public static Color Lighten(Color color, double amount) => Color.FromArgb(
        255,
        (byte)(color.R + (255 - color.R) * amount),
        (byte)(color.G + (255 - color.G) * amount),
        (byte)(color.B + (255 - color.B) * amount));

    public static Color Darken(Color color, double amount) => Color.FromArgb(
        255,
        (byte)(color.R * (1 - amount)),
        (byte)(color.G * (1 - amount)),
        (byte)(color.B * (1 - amount)));
}
