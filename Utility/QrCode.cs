using QRCoder;

namespace Tools365.Utility;

internal static class QrCode
{
    public static byte[] Generate(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Enter text or a link.");
        using var data = QRCodeGenerator.GenerateQrCode(text, QRCodeGenerator.ECCLevel.M, forceUtf8: true);
        using var png = new PngByteQRCode(data);
        return png.GetGraphic(10);
    }
}
