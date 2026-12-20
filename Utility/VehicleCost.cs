namespace Tools365.Utility;

internal readonly record struct VehicleCost(decimal PerKm, decimal Monthly, decimal Yearly)
{
    public static VehicleCost Calculate(decimal monthlyKm, decimal kmPerUnit, decimal rate, decimal otherMonthly)
    {
        if (monthlyKm <= 0 || kmPerUnit <= 0 || rate < 0 || otherMonthly < 0)
            throw new ArgumentOutOfRangeException();

        // Keep the full efficiency precision until each displayed period is calculated.
        decimal monthly = monthlyKm * rate / kmPerUnit + otherMonthly;
        static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
        return new(Round(monthly / monthlyKm), Round(monthly), Round(monthly * 12));
    }
}
