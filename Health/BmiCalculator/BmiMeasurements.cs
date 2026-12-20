using System.Globalization;

namespace Tools365.Health;

internal static class BmiMeasurements
{
    private const double KilogramsPerPound = 0.45359237;
    private const double CentimetersPerInch = 2.54;

    public static double? Parse(string text, bool optional = false)
    {
        text = text.Trim();
        if (optional && text.Length == 0)
            return 0;

        return double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.CurrentCulture, out var value)
            && double.IsFinite(value) ? value : null;
    }

    public static double? ToPounds(double? kilograms) => kilograms / KilogramsPerPound;
    public static double? ToKilograms(double? pounds) => pounds * KilogramsPerPound;

    public static (double Feet, double Inches) ToImperial(double centimeters)
    {
        // Round before splitting so 11.99 inches carries into the next foot.
        var inches = Math.Round(centimeters / CentimetersPerInch, 1);
        return (Math.Floor(inches / 12), inches % 12);
    }

    public static double? ToCentimeters(string feet, string inches)
    {
        var total = Parse(feet, optional: true) * 12 + Parse(inches, optional: true);
        return total == 0 ? null : total * CentimetersPerInch;
    }

    public static double? Calculate(double? kilograms, double? centimeters)
    {
        if (kilograms is not > 0 || centimeters is not > 0)
            return null;

        var meters = centimeters.Value / 100;
        var bmi = kilograms.Value / (meters * meters);
        return double.IsFinite(bmi) && bmi > 0 ? bmi : null;
    }
}
