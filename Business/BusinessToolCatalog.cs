using Tools365.Pages;

namespace Tools365.Business;

public static class BusinessToolCatalog
{
    public static IReadOnlyList<ToolCard> GetCards()
    {
        return new[]
        {
            new ToolCard("Serial Number Generator", "Create formatted serial numbers for products and records."),
            new ToolCard("Product SKU Generator", "Create consistent SKUs from product codes and a sequence."),
            new ToolCard("CNC Feed And Speed Calculator", "Calculate spindle speed and feed rate from cutting parameters."),
            new ToolCard("PO Generator", "Create and save purchase orders in plain text, EDI, JSON or XML."),
            new ToolCard("Quotation Maker", "Prepare a customer quotation with line items, tax, and totals."),
            new ToolCard("Invoice Maker", "Create a customer invoice with line items, tax, and totals."),
            new ToolCard("Format Validator - Documents", "Check GSTIN, PAN, and Aadhaar number formats locally.")
        };
    }
}
