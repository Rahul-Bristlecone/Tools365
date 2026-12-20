namespace Tools365.Utility;

internal readonly record struct ImageSize(uint Width, uint Height)
{
    public bool CanConvert => Width is > 0 and <= 16384 && Height is > 0 and <= 16384 &&
        (long)Width * Height <= 32_000_000;

    public uint Scale(uint pixels, bool byWidth)
    {
        double ratio = byWidth ? (double)Height / Width : (double)Width / Height;
        return (uint)Math.Clamp(Math.Round(pixels * ratio, MidpointRounding.AwayFromZero), 1, uint.MaxValue);
    }
}
