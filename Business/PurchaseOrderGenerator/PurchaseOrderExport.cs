using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml.Linq;

namespace Tools365.Business.PurchaseOrderGenerator;

internal enum PurchaseOrderFormat { Text, Json, Xml, Edifact, X12 }

internal sealed record OrderItem(string Description, decimal Quantity, decimal UnitPrice, decimal LineTotal);

internal sealed record PurchaseOrder(string PurchaseOrderNumber, string Supplier, string? Buyer,
    DateOnly OrderDate, DateOnly? RequestedDeliveryDate, string Currency, List<OrderItem> Items,
    decimal Subtotal, decimal TaxRate, decimal TaxAmount, decimal Total);

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(PurchaseOrder))]
internal sealed partial class OrderJsonContext : JsonSerializerContext { }

internal static class PurchaseOrderExport
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    internal static string Json(PurchaseOrder order) =>
        JsonSerializer.Serialize(order, OrderJsonContext.Default.PurchaseOrder);

    internal static string Xml(PurchaseOrder order) =>
        new XElement("purchaseOrder",
            new XElement("purchaseOrderNumber", order.PurchaseOrderNumber),
            new XElement("supplier", order.Supplier),
            order.Buyer is null ? null : new XElement("buyer", order.Buyer),
            new XElement("orderDate", order.OrderDate.ToString("O", Invariant)),
            order.RequestedDeliveryDate is DateOnly delivery
                ? new XElement("requestedDeliveryDate", delivery.ToString("O", Invariant)) : null,
            new XElement("currency", order.Currency),
            new XElement("items", order.Items.Select(item =>
                new XElement("item",
                    new XElement("description", item.Description),
                    new XElement("quantity", item.Quantity),
                    new XElement("unitPrice", item.UnitPrice),
                    new XElement("lineTotal", item.LineTotal)))),
            new XElement("subtotal", order.Subtotal),
            new XElement("taxRate", order.TaxRate),
            new XElement("taxAmount", order.TaxAmount),
            new XElement("total", order.Total)).ToString();

    // UN/EDIFACT ORDERS D.96A. Without routing IDs the caller supplies the interchange.
    internal static string Edifact(PurchaseOrder order, string sender, string recipient)
    {
        if ((sender.Length == 0) != (recipient.Length == 0))
            throw new FormatException("Enter both EDI IDs or leave both empty for a standalone message.");

        var segments = new List<string>
        {
            "UNH+1+ORDERS:D:96A:UN",
            $"BGM+220+{Field(order.PurchaseOrderNumber, 35, "PO number")}+9",
            "DTM+137:" + order.OrderDate.ToString("yyyyMMdd", Invariant) + ":102"
        };
        if (order.RequestedDeliveryDate is DateOnly date)
            segments.Add("DTM+2:" + date.ToString("yyyyMMdd", Invariant) + ":102");
        if (order.Buyer != null)
            segments.Add("NAD+BY+++" + Components(order.Buyer, 35, 5, "buyer"));
        segments.Add("NAD+SU+++" + Components(order.Supplier, 35, 5, "supplier"));
        segments.Add("TAX+7++++:::" + Number(order.TaxRate, 17));
        segments.Add("CUX+2:" + order.Currency + ":9");

        for (int i = 0; i < order.Items.Count; i++)
        {
            var item = order.Items[i];
            segments.Add("LIN+" + (i + 1).ToString(Invariant));
            segments.Add("IMD+F++:::" + Components(item.Description, 35, 2, "item description"));
            segments.Add("QTY+21:" + Number(item.Quantity, 15));
            segments.Add("MOA+203:" + Number(item.LineTotal, 18));
            segments.Add("PRI+AAA:" + Number(item.UnitPrice, 15));
        }

        segments.Add("UNS+S");
        segments.Add("MOA+79:" + Number(order.Subtotal, 18));
        segments.Add("MOA+176:" + Number(order.TaxAmount, 18));
        segments.Add("MOA+86:" + Number(order.Total, 18));
        segments.Add("CNT+2:" + order.Items.Count.ToString(Invariant));
        segments.Add("UNT+" + (segments.Count + 1).ToString(Invariant) + "+1");

        if (sender.Length != 0)
        {
            string reference = Guid.NewGuid().ToString("N")[..14].ToUpperInvariant();
            string timestamp = DateTime.UtcNow.ToString("yyMMdd':'HHmm", Invariant);
            segments.Insert(0, $"UNB+UNOC:3+{Field(sender, 35, "sender ID")}+{Field(recipient, 35, "recipient ID")}+{timestamp}+{reference}");
            segments.Insert(0, "UNA:+.? ");
            segments.Add("UNZ+1+" + reference);
        }
        return string.Join("'", segments) + "'";
    }

    internal static string X12(PurchaseOrder order, string sender, string recipient, bool test)
    {
        if ((sender.Length == 0) != (recipient.Length == 0))
            throw new FormatException("Enter both EDI IDs or leave both empty for a standalone transaction.");

        static string Element(string value, int limit, string name)
        {
            if (value.Length > limit)
                throw new FormatException($"X12 {name} must be at most {limit} characters.");
            if (value.Any(c => c is < ' ' or > '~' or '*' or '~' or ':'))
                throw new FormatException($"X12 {name} must use printable ASCII without *, ~ or :.");
            return value;
        }

        var segments = new List<string>
        {
            "ST*850*0001",
            "BEG*00*SA*" + Element(order.PurchaseOrderNumber, 22, "PO number") + "**" + order.OrderDate.ToString("yyyyMMdd", Invariant),
            "CUR*BY*" + order.Currency
        };
        if (order.RequestedDeliveryDate is DateOnly delivery)
            segments.Add("DTM*002*" + delivery.ToString("yyyyMMdd", Invariant));
        segments.Add("TXI*ZZ*" + Number(order.TaxAmount, 18) + "*" + Number(order.TaxRate, 10));
        if (order.Buyer != null)
            segments.Add("N1*BY*" + Element(order.Buyer, 60, "buyer"));
        segments.Add("N1*SU*" + Element(order.Supplier, 60, "supplier"));

        for (int i = 0; i < order.Items.Count; i++)
        {
            var item = order.Items[i];
            segments.Add("PO1*" + (i + 1).ToString(Invariant) + "*" + Number(item.Quantity, 15)
                + "*EA*" + Number(item.UnitPrice, 17));
            segments.Add("PID*F****" + Element(item.Description, 80, "item description"));
        }
        segments.Add("CTT*" + order.Items.Count.ToString(Invariant));
        segments.Add("AMT*TT*" + Number(order.Total, 18));
        segments.Add("SE*" + (segments.Count + 1).ToString(Invariant) + "*0001");
        if (sender.Length > 0)
        {
            if (sender.Length < 2 || recipient.Length < 2)
                throw new FormatException("X12 sender and recipient IDs must be 2 to 15 characters long.");
            Element(sender, 15, "sender ID");
            Element(recipient, 15, "recipient ID");
            var now = DateTime.UtcNow;
            var time = now.ToString("HHmm", Invariant);
            var control = Random.Shared.Next(1, 1_000_000_000).ToString("D9", Invariant);
            // ISA is fixed-width, including both blank authorization fields and padded partner IDs.
            segments.Insert(0, $"GS*PO*{sender}*{recipient}*{now.ToString("yyyyMMdd", Invariant)}*{time}*1*X*004010");
            segments.Insert(0, $"ISA*00*          *00*          *ZZ*{sender,-15}*ZZ*{recipient,-15}*" +
                $"{now.ToString("yyMMdd", Invariant)}*{time}*U*00401*{control}*0*{(test ? "T" : "P")}*:");
            segments.Add("GE*1*1");
            segments.Add("IEA*1*" + control);
        }
        return string.Join("~", segments) + "~";
    }

    private static string Number(decimal value, int digits)
    {
        string text = value.ToString("0.############################", Invariant);
        if (text.Count(char.IsDigit) > digits)
            throw new FormatException($"An EDI numeric field exceeds its {digits}-digit limit.");
        return text;
    }

    private static string Components(string value, int width, int count, string name)
    {
        if (value.Length > width * count)
            throw new FormatException($"EDI {name} must be at most {width * count} characters.");
        return string.Join(":", value.Chunk(width).Select(chunk => Field(new string(chunk), width, name)));
    }

    private static string Field(string value, int length, string name)
    {
        if (value.Length > length)
            throw new FormatException($"EDI {name} must be at most {length} characters.");
        if (value.Any(c => char.IsControl(c) || c > 255))
            throw new FormatException($"EDI {name} must use printable Latin-1 characters. Use JSON or XML for other scripts.");
        return value.Replace("?", "??").Replace("+", "?+").Replace(":", "?:").Replace("'", "?'");
    }
}
