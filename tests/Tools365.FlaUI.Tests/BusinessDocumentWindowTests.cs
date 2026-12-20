using FlaUI.Core.AutomationElements;
using System.Text;
using Xunit;

namespace Tools365.FlaUI.Tests;

[Collection("Tools365 desktop")]
public sealed class BusinessDocumentWindowTests : DesktopTest
{
    [Theory]
    [InlineData("Invoice Maker")]
    [InlineData("Quotation Maker")]
    public void SavePdfValidatesAndExportsWithoutGeneratingFirst(string title)
    {
        SelectCategory("Business");
        Invoke(Main, title);
        var window = WindowNamed(title);
        Invoke(window, "Save PDF");
        ById(window, "ValidationBar");
        Assert.Empty(window.ModalWindows);

        ById(window, "SellerBox").AsTextBox().Text = "Test supplier";
        ById(window, "CustomerBox").AsTextBox().Text = "Test buyer";
        var description = window.FindFirstDescendant(cf => cf.ByName("Line item 1 description"));
        Assert.NotNull(description);
        description.AsTextBox().Text = "Service";
        var save = ById(window, "SavePdfButton");
        var path = Path.Combine(AppContext.BaseDirectory, $"document-{Guid.NewGuid():N}.pdf");
        try
        {
            PickFile(window, "Save PDF", path);
            Until(() => File.Exists(path) && new FileInfo(path).Length > 100 && save.IsEnabled,
                "PDF export did not finish", 20);
            Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(File.ReadAllBytes(path), 0, 5));
        }
        finally
        {
            foreach (var dialog in window.ModalWindows.Where(d => d.IsEnabled))
                dialog.Close();
            File.Delete(path);
        }
    }
}
