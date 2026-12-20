namespace Tools365.Family;

internal readonly record struct RoadTrip(decimal Distance, decimal Litres, decimal Fuel, decimal Extras, int People)
{
    public decimal Total => Fuel + Extras;
    public decimal PerPerson => decimal.Round(Total / People, 2, MidpointRounding.AwayFromZero);

    public static RoadTrip Estimate(decimal distance, decimal mileage, decimal price, decimal tolls,
        decimal other, int people, bool roundTrip)
    {
        if (distance <= 0 || mileage <= 0 || price < 0 || tolls < 0 || other < 0 || people < 1)
            throw new ArgumentOutOfRangeException();
        decimal km = roundTrip ? distance * 2 : distance;
        decimal litres = km / mileage;
        return new(km, litres, decimal.Round(litres * price, 2, MidpointRounding.AwayFromZero), tolls + other, people);
    }
}
