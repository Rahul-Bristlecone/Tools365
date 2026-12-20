using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace Tools365.Business.BusinessDocumentGenerator;

internal static class BusinessDocumentPdf
{
    private static readonly Color Ink = Color.FromRgb(30, 46, 63);
    private static readonly Color Muted = Color.FromRgb(77, 98, 116);
    private static readonly Color Accent = Color.FromRgb(18, 97, 107);
    private static readonly Color Tint = Color.FromRgb(230, 244, 243);
    private static readonly Color Rule = Color.FromRgb(211, 222, 228);

    static BusinessDocumentPdf() => GlobalFontSettings.UseWindowsFontsUnderWindows = true;

    internal static byte[] Render(BusinessDocumentDetails data)
    {
        var document = new Document();
        document.Info.Title = $"{data.Title} {data.Number}";
        document.Info.Author = data.Seller;
        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Arial";
        normal.Font.Size = 10;
        normal.Font.Color = Ink;

        var section = document.AddSection();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.LeftMargin = section.PageSetup.RightMargin = Unit.FromMillimeter(19);
        section.PageSetup.TopMargin = Unit.FromMillimeter(20);
        section.PageSetup.BottomMargin = Unit.FromMillimeter(22);
        section.PageSetup.FooterDistance = Unit.FromMillimeter(12);

        var footer = section.Footers.Primary.AddParagraph();
        footer.Format.Font.Size = 9;
        footer.Format.Font.Color = Muted;
        footer.Format.Borders.Top.Width = 0.5;
        footer.Format.Borders.Top.Color = Rule;
        footer.Format.Borders.DistanceFromTop = 6;
        footer.Format.AddTabStop(Unit.FromMillimeter(172), TabAlignment.Right);
        footer.AddText(data.Title);
        footer.AddTab();
        footer.AddText("Page ");
        footer.AddPageField();
        footer.AddText(" of ");
        footer.AddNumPagesField();

        var heading = section.AddParagraph(data.Title);
        heading.Format.Font.Size = 27;
        heading.Format.Font.Bold = true;
        heading.Format.Font.Color = Accent;
        heading.Format.SpaceAfter = 4;
        var number = section.AddParagraph(data.Number);
        number.Format.Font.Size = 13;
        number.Format.SpaceAfter = 18;

        var parties = TableWithColumns(section, 86, 86);
        var names = parties.AddRow();
        AddField(names.Cells[0], "FROM", data.Seller);
        AddField(names.Cells[1], "CUSTOMER", data.Customer);
        var dates = parties.AddRow();
        AddField(dates.Cells[0], "DATE", data.Date);
        if (data.EndDate != null)
            AddField(dates.Cells[1], data.EndDateLabel.ToUpperInvariant(), data.EndDate);

        var caption = section.AddParagraph("LINE ITEMS  /  " + data.Currency);
        caption.Format.SpaceBefore = 20;
        caption.Format.SpaceAfter = 7;
        caption.Format.Font.Bold = true;
        caption.Format.KeepWithNext = true;

        var items = TableWithColumns(section, 76, 21, 36, 39);
        items.Rows.VerticalAlignment = VerticalAlignment.Center;
        for (int i = 1; i < 4; i++)
            items.Columns[i].Format.Alignment = ParagraphAlignment.Right;
        var header = items.AddRow();
        header.HeadingFormat = true;
        header.Shading.Color = Ink;
        header.Format.Font.Color = Colors.White;
        header.Format.Font.Bold = true;
        SetCells(header, "Description", "Qty", "Unit price", "Amount");
        foreach (var item in data.Items)
        {
            var row = items.AddRow();
            row.Borders.Bottom.Color = Rule;
            row.Borders.Bottom.Width = 0.5;
            SetCells(row, item.Description, item.Quantity, item.UnitPrice, item.Amount);
        }

        var summary = TableWithColumns(section, 76, 44, 52);
        var subtotal = summary.AddRow();
        subtotal.KeepWith = 2;
        subtotal.TopPadding = 12;
        AddAmount(subtotal, "Subtotal", data.Subtotal);
        AddAmount(summary.AddRow(), data.TaxLabel, data.Tax);
        var total = summary.AddRow();
        total.Format.Font.Size = 12;
        total.Format.Font.Bold = true;
        total.Format.Font.Color = Accent;
        total.Cells[1].Shading.Color = total.Cells[2].Shading.Color = Tint;
        AddAmount(total, "Total (" + data.Currency + ")", data.Total);

        if (data.Terms.Length > 0)
        {
            var terms = section.AddParagraph("TERMS AND NOTES");
            terms.Format.SpaceBefore = 22;
            terms.Format.SpaceAfter = 6;
            terms.Format.Font.Bold = true;
            terms.Format.Font.Color = Accent;
            terms.Format.KeepWithNext = true;
            foreach (var line in data.Terms.ReplaceLineEndings("\n").Split('\n'))
                section.AddParagraph(line).Format.SpaceAfter = 3;
        }

        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();
        using var stream = new MemoryStream();
        using var pdf = renderer.PdfDocument;
        pdf.Save(stream, false);
        return stream.ToArray();
    }

    private static Table TableWithColumns(Section section, params int[] widths)
    {
        var table = section.AddTable();
        table.Rows.LeftIndent = 0;
        table.TopPadding = table.BottomPadding = 6;
        table.LeftPadding = table.RightPadding = 7;
        foreach (int width in widths)
            table.AddColumn(Unit.FromMillimeter(width));
        return table;
    }

    private static void AddField(Cell cell, string label, string value)
    {
        var caption = cell.AddParagraph(label);
        caption.Format.Font.Color = Muted;
        caption.Format.Font.Size = 8;
        caption.Format.Font.Bold = true;
        caption.Format.SpaceAfter = 4;
        cell.AddParagraph(value).Format.Font.Size = 11;
        cell.Shading.Color = Color.FromRgb(245, 248, 250);
    }

    private static void SetCells(Row row, params string[] values)
    {
        for (int i = 0; i < values.Length; i++)
            row.Cells[i].AddParagraph(values[i]);
    }

    private static void AddAmount(Row row, string label, string value)
    {
        row.Cells[1].AddParagraph(label);
        row.Cells[2].AddParagraph(value).Format.Alignment = ParagraphAlignment.Right;
    }
}
