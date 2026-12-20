using Windows.Graphics.Imaging;
using Windows.Foundation;
using Windows.Storage.Streams;

namespace Tools365.Utility;

internal static class ImageConversion
{
    public static async Task<byte[]> ConvertAsync(BitmapDecoder decoder, ImageSize size, bool jpeg, float quality)
    {
        if (!size.CanConvert)
            throw new ArgumentOutOfRangeException(nameof(size));

        var transform = new BitmapTransform
        {
            ScaledWidth = decoder.OrientedPixelWidth == decoder.PixelWidth ? size.Width : size.Height,
            ScaledHeight = decoder.OrientedPixelWidth == decoder.PixelWidth ? size.Height : size.Width,
            InterpolationMode = BitmapInterpolationMode.Fant
        };
        var data = await decoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied,
            transform, ExifOrientationMode.RespectExifOrientation, ColorManagementMode.ColorManageToSRgb);
        byte[] pixels = data.DetachPixelData();
        using var output = new InMemoryRandomAccessStream();
        BitmapEncoder encoder;
        if (jpeg)
        {
            // Composite transparent pixels over white before dropping the alpha channel.
            for (int i = 0; i < pixels.Length; i += 4)
            {
                int white = 255 - pixels[i + 3];
                for (int j = i; j < i + 3; j++)
                    pixels[j] = (byte)Math.Min(255, pixels[j] + white);
                pixels[i + 3] = 255;
            }
            var options = new BitmapPropertySet
            {
                ["ImageQuality"] = new BitmapTypedValue(quality, PropertyType.Single)
            };
            encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId, output, options);
        }
        else
        {
            encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, output);
        }
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, jpeg ? BitmapAlphaMode.Ignore : BitmapAlphaMode.Premultiplied,
            size.Width, size.Height, 96, 96, pixels);
        await encoder.FlushAsync();
        output.Seek(0);
        using var reader = new DataReader(output);
        var bytes = new byte[checked((int)output.Size)];
        await reader.LoadAsync((uint)bytes.Length);
        reader.ReadBytes(bytes);
        return bytes;
    }
}
