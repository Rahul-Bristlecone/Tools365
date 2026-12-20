using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.Windows.Storage.Pickers;
using Windows.Graphics.Imaging;

namespace Tools365.Utility;

public sealed partial class ImageSizeConverterWindow : Window
{
    public ImageSizeConverterWindow()
    {
        InitializeComponent();
        ToolWindowLayout.Initialize(this, 630, 560);
    }

    private ImageSize _original;
    private string? _path;
    private byte[]? _converted;
    private bool _updating;
    private int _revision;

    private async void Choose(object sender, RoutedEventArgs e)
    {
        try
        {
            var picker = new FileOpenPicker(AppWindow.Id);
            foreach (var extension in new[] { ".jpg", ".jpeg", ".png" })
                picker.FileTypeFilter.Add(extension);
            var file = await picker.PickSingleFileAsync();
            if (file == null)
                return;
            using var stream = File.OpenRead(file.Path).AsRandomAccessStream();
            var decoder = await BitmapDecoder.CreateAsync(stream);
            _original = new(decoder.OrientedPixelWidth, decoder.OrientedPixelHeight);
            _path = file.Path;
            SourceText.Text = $"{Path.GetFileName(_path)}   •   {_original.Width} × {_original.Height}   •   {stream.Size / 1024d:N1} KB";
            _updating = true;
            WidthBox.Text = _original.Width.ToString();
            HeightBox.Text = _original.Height.ToString();
            _updating = false;
            FormatBox.SelectedIndex = decoder.DecoderInformation.CodecId == BitmapDecoder.PngDecoderId ? 1 : 0;
            Options.Visibility = Visibility.Visible;
            ResetOutput();
        }
        catch (Exception ex) { Warn(ex.Message); }
    }

    private void ResizeChanged(TextBox sender, TextBoxTextChangingEventArgs e)
    {
        if (_updating || _path == null)
            return;
        ResetOutput();
        if (Locked.IsChecked == true)
            UpdateAspect(sender);
    }

    private void LockChanged(object sender, RoutedEventArgs e)
    {
        if (_path != null)
        {
            ResetOutput();
            UpdateAspect(WidthBox);
        }
    }

    private void UpdateAspect(TextBox source)
    {
        if (!uint.TryParse(source.Text, out uint pixels) || pixels == 0)
            return;
        _updating = true;
        var target = source == WidthBox ? HeightBox : WidthBox;
        target.Text = _original.Scale(pixels, source == WidthBox).ToString();
        _updating = false;
    }

    private void FormatChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Quality == null)
            return;
        Quality.Visibility = FormatBox.SelectedIndex == 0 ? Visibility.Visible : Visibility.Collapsed;
        ResetOutput();
    }

    private void QualityChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        ((Slider)sender).Header = $"JPEG quality ({e.NewValue:0}%)";
        ResetOutput();
    }

    private void ResetOutput()
    {
        _revision++;
        _converted = null;
        if (ResultPanel == null)
            return;
        ValidationBar.IsOpen = false;
        SaveButton.IsEnabled = false;
        ResultPanel.Visibility = Visibility.Collapsed;
    }

    private void Warn(string message)
    {
        ValidationBar.Title = message;
        ValidationBar.Severity = InfoBarSeverity.Warning;
        ValidationBar.ShowForAction();
    }

    private async void ConvertImage(object sender, RoutedEventArgs e)
    {
        if (_path == null)
            return;
        if (!uint.TryParse(WidthBox.Text, out uint width) || !uint.TryParse(HeightBox.Text, out uint height) ||
            !new ImageSize(width, height).CanConvert)
        {
            Warn("Enter dimensions from 1 to 16,384 pixels, up to 32 megapixels total.");
            return;
        }

        var button = (Button)sender;
        button.IsEnabled = false;
        int revision = _revision;
        bool jpeg = FormatBox.SelectedIndex == 0;
        float quality = (float)(Quality.Value / 100);
        try
        {
            using var stream = File.OpenRead(_path).AsRandomAccessStream();
            var decoder = await BitmapDecoder.CreateAsync(stream);
            var bytes = await Task.Run(() => ImageConversion.ConvertAsync(decoder, new(width, height), jpeg, quality));
            using var preview = new MemoryStream(bytes).AsRandomAccessStream();
            var image = new BitmapImage { DecodePixelWidth = (int)Math.Min(width, 600u) };
            await image.SetSourceAsync(preview);
            if (revision != _revision)
                return;
            Preview.Source = image;
            _converted = bytes;
            OutputText.Text = $"{width} × {height} px   •   {bytes.Length / 1024d:N1} KB";
            SaveButton.IsEnabled = true;
            ToolWindowLayout.ShowResults(ResultPanel);
        }
        catch (Exception ex) { Warn(ex.Message); }
        finally { button.IsEnabled = true; }
    }

    private async void Save(object sender, RoutedEventArgs e)
    {
        if (_converted != null)
            await ImageExport.SaveAsync(AppWindow.Id, ValidationBar, Path.GetFileNameWithoutExtension(_path) + "-resized",
                FormatBox.SelectedIndex == 0 ? ".jpg" : ".png", _converted);
    }
}
