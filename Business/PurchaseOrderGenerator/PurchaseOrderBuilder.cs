using System.Globalization;
using System.Text;

namespace Tools365.Business.PurchaseOrderGenerator;

internal sealed record PurchaseOrderLine(string Description, double Quantity, double UnitPrice);

internal sealed record PurchaseOrderResult(
    string Document,
    decimal Subtotal,
    decimal TaxAmount,
    decimal Total,
    string ErrorMessage = "")
{
    public bool IsValid => ErrorMessage.Length == 0;
}

internal static class PurchaseOrderBuilder
{
    public static PurchaseOrderResult Build(
        string purchaseOrderNumber,
        string supplier,
        string buyer,
        DateTimeOffset? orderDate,
        DateTimeOffset? deliveryDate,
        string currencyCode,
        double taxRate,
        IReadOnlyList<PurchaseOrderLine> lines,
        PurchaseOrderFormat format = PurchaseOrderFormat.Text,
        string senderId = "",
        string recipientId = "",
        bool testInterchange = false)
    {
        var number = purchaseOrderNumber.Trim();
        var vendor = supplier.Trim();
        if (number.Length == 0)
        {
            return Invalid("Purchase order number is required.");
        }

        if (vendor.Length == 0)
        {
            return Invalid("Supplier name is required.");
        }

        if (orderDate is null)
        {
            return Invalid("Choose an order date.");
        }

        if (deliveryDate is not null && deliveryDate.Value.Date < orderDate.Value.Date)
        {
            return Invalid("The delivery date cannot be earlier than the order date.");
        }

        if (currencyCode is not ("INR" or "USD" or "EUR" or "GBP"))
        {
            return Invalid("Choose a supported currency.");
        }

        if (!double.IsFinite(taxRate) || taxRate < 0 || taxRate > 100)
        {
            return Invalid("Tax rate must be between 0% and 100%.");
        }

        if (lines.Count is < 1 or > 100)
        {
            return Invalid("A purchase order must contain between 1 and 100 line items.");
        }

        var items = new List<OrderItem>(lines.Count);
        decimal subtotal = 0;
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line.Description))
            {
                return Invalid("Each line item must have a description.");
            }

            if (!double.IsFinite(line.Quantity) || line.Quantity <= 0)
            {
                return Invalid("Each item quantity must be a positive number.");
            }

            if (!double.IsFinite(line.UnitPrice) || line.UnitPrice < 0)
            {
                return Invalid("Each unit price must be zero or greater.");
            }

            try
            {
                var quantity = (decimal)line.Quantity;
                var price = (decimal)line.UnitPrice;
                if (quantity == 0 || (line.UnitPrice > 0 && price == 0))
                    return Invalid("Quantity or price is too small to represent.");
                var item = new OrderItem(line.Description.Trim(), quantity, price, quantity * price);
                items.Add(item);
                subtotal += item.LineTotal;
            }
            catch (OverflowException)
            {
                return Invalid("The order amounts are too large to calculate.");
            }
        }

        decimal taxAmount;
        try
        {
            taxAmount = decimal.Round(subtotal * (decimal)taxRate / 100m, 2, MidpointRounding.AwayFromZero);
        }
        catch (OverflowException)
        {
            return Invalid("The tax amount is too large to calculate.");
        }

        decimal total;
        try
        {
            total = subtotal + taxAmount;
        }
        catch (OverflowException)
        {
            return Invalid("The order total is too large to calculate.");
        }

        var order = new PurchaseOrder(number, vendor, string.IsNullOrWhiteSpace(buyer) ? null : buyer.Trim(),
            DateOnly.FromDateTime(orderDate.Value.Date),
            deliveryDate.HasValue ? DateOnly.FromDateTime(deliveryDate.Value.Date) : null,
            currencyCode, items, subtotal, (decimal)taxRate, taxAmount, total);
        try
        {
            var document = format switch
            {
                PurchaseOrderFormat.Text => Summary(order),
                PurchaseOrderFormat.Json => PurchaseOrderExport.Json(order),
                PurchaseOrderFormat.Xml => PurchaseOrderExport.Xml(order),
                PurchaseOrderFormat.Edifact => PurchaseOrderExport.Edifact(order, senderId.Trim(), recipientId.Trim()),
                PurchaseOrderFormat.X12 => PurchaseOrderExport.X12(order, senderId.Trim(), recipientId.Trim(), testInterchange),
                _ => throw new FormatException("Choose a supported output format.")
            };
            return new PurchaseOrderResult(document, subtotal, taxAmount, total);
        }
        catch (FormatException ex)
        {
            return Invalid(ex.Message);
        }
        catch (ArgumentException) when (format == PurchaseOrderFormat.Xml)
        {
            return Invalid("Remove characters that are not valid in XML.");
        }
    }

    private static string Summary(PurchaseOrder order)
    {
        var culture = GetCurrencyCulture(order.Currency);
        var document = new StringBuilder();
        document.AppendLine("PURCHASE ORDER");
        document.AppendLine($"PO number: {order.PurchaseOrderNumber}");
        document.AppendLine($"Supplier: {order.Supplier}");
        if (order.Buyer != null)
        {
            document.AppendLine($"Buyer: {order.Buyer}");
        }

        document.AppendLine($"Order date: {order.OrderDate:yyyy-MM-dd}");
        if (order.RequestedDeliveryDate is not null)
        {
            document.AppendLine($"Requested delivery date: {order.RequestedDeliveryDate.Value:yyyy-MM-dd}");
        }

        document.AppendLine();
        document.AppendLine("ITEMS");
        document.AppendLine("Description | Quantity | Unit price | Line total");
        foreach (var line in order.Items)
        {
            document.AppendLine(
                $"{line.Description} | {line.Quantity.ToString("0.##", CultureInfo.InvariantCulture)} | " +
                $"{line.UnitPrice.ToString("N2", culture)} | {line.LineTotal.ToString("N2", culture)}");
        }

        document.AppendLine();
        document.AppendLine($"Subtotal: {order.Subtotal.ToString("N2", culture)} {order.Currency}");
        document.AppendLine($"Tax ({order.TaxRate.ToString("0.##", CultureInfo.InvariantCulture)}%): {order.TaxAmount.ToString("N2", culture)} {order.Currency}");
        document.AppendLine($"TOTAL: {order.Total.ToString("N2", culture)} {order.Currency}");

        return document.ToString();
    }

    private static CultureInfo GetCurrencyCulture(string currencyCode) =>
        currencyCode switch
        {
            "INR" => CultureInfo.GetCultureInfo("en-IN"),
            "EUR" => CultureInfo.GetCultureInfo("de-DE"),
            "GBP" => CultureInfo.GetCultureInfo("en-GB"),
            _ => CultureInfo.GetCultureInfo("en-US")
        };

    private static PurchaseOrderResult Invalid(string message) =>
        new(string.Empty, 0, 0, 0, message);
}
