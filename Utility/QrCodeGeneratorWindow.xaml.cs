using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Tools365.Utility;

public sealed partial class QrCodeGeneratorWindow : Window
{
    public QrCodeGeneratorWindow()
    {
        InitializeComponent();
        ToolWindowLayout.Initialize(this, 560, 560);
    }

    private byte[]? _png;

    private void Changed(object sender, TextChangedEventArgs e)
    {
        _png = null;
        SaveButton.IsEnabled = false;
        ResultPanel.Visibility = Visibility.Collapsed;
    }

    private async void Generate(object sender, RoutedEventArgs e)
    {
        var text = InputBox.Text;
        var button = (Button)sender;
        button.IsEnabled = false;
        ValidationBar.IsOpen = false;
        try
        {
            byte[] png = await Task.Run(() => QrCode.Generate(text));
            using var stream = new MemoryStream(png).AsRandomAccessStream();
            var preview = new BitmapImage();
            await preview.SetSourceAsync(stream);
            if (InputBox.Text != text)
                return;
            _png = png;
            Preview.Source = preview;
            SaveButton.IsEnabled = true;
            ToolWindowLayout.ShowResults(ResultPanel);
            ToolWindowLayout.ExpandToFit(this);
        }
        catch (Exception ex)
        {
            ValidationBar.Severity = InfoBarSeverity.Warning;
            ValidationBar.Title = ex is QRCoder.Exceptions.DataTooLongException
                ? "This text is too long for a QR code. Shorten it and try again." : ex.Message;
            ValidationBar.ShowForAction();
        }
        finally { button.IsEnabled = true; }
    }

    private async void Save(object sender, RoutedEventArgs e)
    {
        if (_png == null)
            return;
        await ImageExport.SaveAsync(AppWindow.Id, ValidationBar, "QR Code", ".png", _png);
    }
}
