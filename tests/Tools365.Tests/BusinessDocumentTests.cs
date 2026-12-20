using PdfSharp.Pdf.IO;
using Tools365.Business.BusinessDocumentGenerator;
using Xunit;

namespace Tools365.Tests;

public class BusinessDocumentTests
{
    [Theory]
    [InlineData(BusinessDocumentType.Invoice, 3)]
    [InlineData(BusinessDocumentType.Quotation, 100)]
    public void PdfUsesTheValidatedDocumentAndPaginates(BusinessDocumentType type, int count)
    {
        var date = new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero);
        var number = type == BusinessDocumentType.Invoice ? "INV-2026-028" : "QUO-2026-052";
        var lines = Enumerable.Range(1, count).Select(i => new BusinessDocumentLine(
            i == 1 ? "Site survey and installation of ceiling-mounted lighting at the customer premises" :
            $"Lighting assembly - unit {i:D2}", 2.5, 1200)).ToList();
        var result = BusinessDocumentBuilder.Build(type, number, "Café & Co. Lighting", "West Park Studios",
            "Please reference the document number in all correspondence.\nDelivery within 14 days of confirmation.",
            date, date.AddDays(30), "INR", 18, lines);
        Assert.True(result.IsValid);
        Assert.NotNull(result.Details);
        Assert.Equal(count * 3540m, result.Total);
        Assert.Contains(result.Details.Total, result.Document);
        Assert.Equal(type == BusinessDocumentType.Invoice ? "Due date" : "Valid until", result.Details.EndDateLabel);

        byte[] bytes = BusinessDocumentPdf.Render(result.Details);
        using var stream = new MemoryStream(bytes);
        using var pdf = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        Assert.Equal($"{result.Details.Title} {number}", pdf.Info.Title);
        Assert.True(count == 3 ? pdf.PageCount == 1 : pdf.PageCount > 1);
        if (Environment.GetEnvironmentVariable("TOOLS365_PDF_SAMPLES") is string folder)
            File.WriteAllBytes(Path.Combine(folder, $"{type}.pdf"), bytes);
    }

    [Fact]
    public void MissingCustomerCannotBeExported()
    {
        var result = BusinessDocumentBuilder.Build(BusinessDocumentType.Invoice, "INV-1", "Store", "", "",
            DateTimeOffset.Now, null, "USD", 0, [new("Item", 1, 10)]);
        Assert.False(result.IsValid);
        Assert.Null(result.Details);
    }
}
