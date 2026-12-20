namespace Tools365.Finance;

internal static class BasePriceCalculation
{
    public static (decimal BasePrice, decimal Tax) Calculate(decimal total, decimal rate)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(total);
        ArgumentOutOfRangeException.ThrowIfNegative(rate);
        // Round once, then derive the tax so both displayed amounts sum to the total.
        var basePrice = decimal.Round(total / (1m + rate / 100m), 2, MidpointRounding.AwayFromZero);
        return (basePrice, total - basePrice);
    }
}
