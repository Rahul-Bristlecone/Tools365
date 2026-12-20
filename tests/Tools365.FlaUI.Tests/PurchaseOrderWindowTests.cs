using FlaUI.Core.AutomationElements;
using System.Text.Json;
using System.Xml.Linq;
using Xunit;

namespace Tools365.FlaUI.Tests;

[Collection("Tools365 desktop")]
public sealed class PurchaseOrderWindowTests : DesktopTest
{
    [Fact]
    public void OneOrderCanBeGeneratedInAllFormats()
    {
        SelectCategory("Business");
        Invoke(Main, "PO Generator");
        var window = WindowNamed("PO Generator");
        var preview = ById(window, "OutputBox").AsTextBox();
        var formats = ById(window, "FormatBox").AsComboBox();
        var save = ById(window, "SaveButton");
        Assert.False(save.IsEnabled);
        ById(window, "PurchaseOrderNumberBox").AsTextBox().Text = "PO-37";
        ById(window, "SupplierBox").AsTextBox().Text = "Parts & Co";
        var description = window.FindFirstDescendant(cf => cf.ByName("Line item 1 description"));
        Assert.NotNull(description);
        description.AsTextBox().Text = "Cable + stand";
        Until(() => description.AsTextBox().Text == "Cable + stand" &&
            ById(window, "SupplierBox").AsTextBox().Text == "Parts & Co", "Order fields were not populated");
        Invoke(window, "Generate purchase order");
        Until(() => preview.Text.StartsWith("PURCHASE ORDER") && save.IsEnabled, "Missing text preview");

        formats.Select(1);
        Until(() => preview.Text.StartsWith("{"), "Missing JSON preview");
        using var json = JsonDocument.Parse(preview.Text);
        Assert.Equal("Parts & Co", json.RootElement.GetProperty("supplier").GetString());

        formats.Select(2);
        Until(() => preview.Text.StartsWith("<purchaseOrder>"), "Missing XML preview");
        Assert.Equal("PO-37", (string?)XElement.Parse(preview.Text).Element("purchaseOrderNumber"));

        formats.Select(3);
        Until(() => preview.Text.StartsWith("UNH+") && preview.Text.Contains("Cable ?+ stand"), "Missing EDI preview");
        ById(window, "SenderBox").AsTextBox().Text = "BUYER";
        Until(() => !save.IsEnabled && preview.Text.Length == 0, "Stale order after editing the sender ID");
        Invoke(window, "Generate purchase order");
        ById(window, "ValidationBar");
        Assert.False(save.IsEnabled);
        ById(window, "RecipientBox").AsTextBox().Text = "SUPPLIER";
        Invoke(window, "Generate purchase order");
        Until(() => preview.Text.Contains("UNB+UNOC:3+BUYER+SUPPLIER+") && save.IsEnabled, "Missing EDI interchange");
        formats.Select(4);
        Until(() => preview.Text.StartsWith("ISA*") && preview.Text.Contains("ST*850*0001~"), "Missing X12 interchange");
        ById(window, "TestInterchangeBox").Patterns.Toggle.Pattern.Toggle();
        Until(() => !save.IsEnabled, "Changing the interchange mode should clear the order");
        Invoke(window, "Generate purchase order");
        Until(() => preview.Text.Contains("*T*:~") && save.IsEnabled, "Missing X12 test flag");
        Assert.True(ById(window, "CopyButton").IsEnabled);

        var path = Path.Combine(AppContext.BaseDirectory, $"PO-{Guid.NewGuid():N}.edi");
        var expected = preview.Text;
        try
        {
            PickFile(window, "Save purchase order", path);
            Until(() => File.Exists(path) && new FileInfo(path).Length == expected.Length,
                "Saved X12 file did not reach the expected byte count", 20);
            Assert.Equal(expected, File.ReadAllText(path));
        }
        finally
        {
            foreach (var dialog in window.ModalWindows.Where(d => d.IsEnabled))
                dialog.Close();
            File.Delete(path);
        }
    }
}
