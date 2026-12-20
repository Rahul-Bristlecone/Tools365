using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using Tools365.Business.PurchaseOrderGenerator;
using Xunit;

namespace Tools365.Tests;

public sealed class PurchaseOrderTests
{
    private static PurchaseOrderResult Build(PurchaseOrderFormat format, string sender = "", string recipient = "",
        string description = "Café + bolts: O'Brien?", bool optional = true, bool test = false) =>
        PurchaseOrderBuilder.Build("PO-123", "Parts & Co", optional ? "Buyer" : "",
            new DateTimeOffset(2026, 4, 10, 0, 0, 0, TimeSpan.FromHours(5.5)),
            optional ? new DateTimeOffset(2026, 4, 20, 0, 0, 0, TimeSpan.Zero) : null, "EUR", 18,
            [new(description, 2.5, 10.50), new("Service", 1, 20)], format, sender, recipient, test);

    [Fact]
    public void StructuredFormatsPreserveUnicodeDatesPricesAndTax()
    {
        const string description = "वस्तु <A> & \"B\"";
        var json = Build(PurchaseOrderFormat.Json, description: description);
        var xml = Build(PurchaseOrderFormat.Xml, description: description);
        using var doc = JsonDocument.Parse(json.Document);
        var root = doc.RootElement;
        var order = XElement.Parse(xml.Document);
        Assert.Equal("PO-123", root.GetProperty("purchaseOrderNumber").GetString());
        Assert.Equal("Parts & Co", (string?)order.Element("supplier"));
        Assert.Equal("Buyer", root.GetProperty("buyer").GetString());
        Assert.Equal("2026-04-10", root.GetProperty("orderDate").GetString());
        Assert.Equal("2026-04-20", (string?)order.Element("requestedDeliveryDate"));
        Assert.Equal("EUR", root.GetProperty("currency").GetString());
        Assert.Equal(description, root.GetProperty("items")[0].GetProperty("description").GetString());
        var items = order.Element("items")!.Elements("item").ToList();
        Assert.Equal(2, items.Count);
        Assert.Equal(description, (string?)items[0].Element("description"));
        Assert.Equal(26.25m, (decimal)items[0].Element("lineTotal")!);
        Assert.Equal(46.25m, root.GetProperty("subtotal").GetDecimal());
        Assert.Equal(8.33m, (decimal)order.Element("taxAmount")!);
        Assert.Equal(54.58m, root.GetProperty("total").GetDecimal());
        Assert.Equal(54.58m, (decimal)order.Element("total")!);
        Assert.StartsWith("PURCHASE ORDER", Build(PurchaseOrderFormat.Text).Document);
    }

    [Fact]
    public void OmittedFieldsAreAbsentInAllStructuredFormats()
    {
        using var json = JsonDocument.Parse(Build(PurchaseOrderFormat.Json, optional: false).Document);
        var xml = XElement.Parse(Build(PurchaseOrderFormat.Xml, optional: false).Document);
        foreach (var name in new[] { "buyer", "requestedDeliveryDate" })
        {
            Assert.False(json.RootElement.TryGetProperty(name, out _));
            Assert.Null(xml.Element(name));
        }
        var edi = Build(PurchaseOrderFormat.Edifact, optional: false).Document;
        Assert.StartsWith("UNH+1+ORDERS:D:96A:UN'", edi);
        Assert.DoesNotContain("NAD+BY", edi);
        Assert.DoesNotContain("DTM+2:", edi);
    }

    [Fact]
    public void EdifactEscapesDelimitersAndUsesInvariantAmounts()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            var edi = Build(PurchaseOrderFormat.Edifact).Document;
            Assert.Contains("BGM+220+PO-123+9'DTM+137:20260410:102'DTM+2:20260420:102'", edi);
            Assert.Contains("IMD+F++:::Café ?+ bolts?: O?'Brien??'", edi);
            Assert.Contains("QTY+21:2.5'MOA+203:26.25'PRI+AAA:10.5'", edi);
            Assert.Contains("MOA+79:46.25'MOA+176:8.33'MOA+86:54.58'CNT+2:2'", edi);
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [Fact]
    public void InterchangeReferencesAndMessageCountsMatch()
    {
        var edi = Build(PurchaseOrderFormat.Edifact, "BUYER01", "VENDOR01", "Widget").Document;
        Assert.StartsWith("UNA:+.? 'UNB+UNOC:3+BUYER01+VENDOR01+", edi);
        var segments = edi.Split('\'', StringSplitOptions.RemoveEmptyEntries);
        var reference = segments[1].Split('+')[^1];
        Assert.Equal($"UNZ+1+{reference}", segments[^1]);
        Assert.Equal($"UNT+{segments.Length - 3}+1", segments[^2]);
        Assert.Equal(2, segments.Count(s => s.StartsWith("LIN+")));
    }

    [Fact]
    public void X12StandaloneHasLineDetailsAndControlCount()
    {
        var edi = Build(PurchaseOrderFormat.X12, description: "Widget").Document;
        Assert.StartsWith("ST*850*0001~BEG*00*SA*PO-123**20260410~CUR*BY*EUR~DTM*002*20260420~", edi);
        Assert.Contains("TXI*ZZ*8.33*18~", edi);
        Assert.Contains("PO1*1*2.5*EA*10.5~PID*F****Widget~", edi);
        Assert.Contains("CTT*2~AMT*TT*54.58~", edi);
        Assert.EndsWith($"SE*{edi.Count(c => c == '~')}*0001~", edi);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void X12EnvelopeUsesFixedWidthIsaAndMatchingControls(bool test)
    {
        var edi = Build(PurchaseOrderFormat.X12, "BUYER01", "VENDOR01", "Widget", test: test).Document;
        Assert.Equal(105, edi.IndexOf('~'));
        var segments = edi.Split('~', StringSplitOptions.RemoveEmptyEntries);
        var isa = segments[0].Split('*');
        Assert.Equal("BUYER01".PadRight(15), isa[6]);
        Assert.Equal("VENDOR01".PadRight(15), isa[8]);
        Assert.Equal(test ? "T" : "P", isa[15]);
        Assert.Equal(9, isa[13].Length);
        Assert.Equal($"IEA*1*{isa[13]}", segments[^1]);
        Assert.EndsWith("*1*X*004010", segments[1]);
        Assert.Equal("GE*1*1", segments[^2]);
        Assert.Equal($"SE*{segments.Length - 4}*0001", segments[^3]);
    }

    [Fact]
    public void InvalidInputsDoNotProducePartialDocuments()
    {
        Assert.False(Build(PurchaseOrderFormat.X12, description: "XX~SE*2").IsValid);
        Assert.False(Build(PurchaseOrderFormat.X12, "sender", "", "Widget").IsValid);
        Assert.False(Build(PurchaseOrderFormat.X12, description: "Café").IsValid);
        Assert.False(Build(PurchaseOrderFormat.Edifact, "only-sender").IsValid);
        Assert.False(Build(PurchaseOrderFormat.Edifact, description: "商品").IsValid);
        Assert.False(Build(PurchaseOrderFormat.Edifact, description: new string('a', 71)).IsValid);
        Assert.False(Build(PurchaseOrderFormat.Xml, description: "bad\u0001").IsValid);
        foreach (var format in Enum.GetValues<PurchaseOrderFormat>())
            Assert.False(Build(format, description: " ").IsValid);
    }
}
