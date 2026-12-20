using Microsoft.UI;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Windows.Storage.Pickers;

namespace Tools365.Utility;

internal static class ImageExport
{
    public static async Task SaveAsync(WindowId owner, InfoBar bar, string name, string extension, byte[] bytes)
    {
        try
        {
            var picker = new FileSavePicker(owner) { SuggestedFileName = name };
            picker.FileTypeChoices.Add(extension == ".png" ? "PNG image" : "JPEG image", new[] { extension });
            var file = await picker.PickSaveFileAsync();
            if (file == null)
                return;
            await File.WriteAllBytesAsync(file.Path, bytes);
            bar.Severity = InfoBarSeverity.Success;
            bar.Title = $"Saved {Path.GetFileName(file.Path)}";
        }
        catch (Exception ex)
        {
            bar.Severity = InfoBarSeverity.Error;
            bar.Title = ex.Message;
        }
        bar.ShowForAction();
    }
}
