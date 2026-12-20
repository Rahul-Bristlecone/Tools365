namespace Tools365.Finance;

internal readonly record struct Gratuity(int ServiceYears, decimal Gross)
{
    public decimal Payable => Math.Min(Gross, 2_000_000m);

    public static Gratuity Estimate(decimal monthlyWages, int years, int months)
    {
        if (monthlyWages <= 0 || years is < 5 or > 100 || months is < 0 or > 11)
            throw new ArgumentOutOfRangeException();
        int counted = years + (months > 6 ? 1 : 0);
        return new(counted, decimal.Round(monthlyWages * 15 * counted / 26, 2, MidpointRounding.AwayFromZero));
    }
}
