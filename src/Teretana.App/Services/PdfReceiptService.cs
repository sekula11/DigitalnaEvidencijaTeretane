using System.Diagnostics;
using System.IO;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Teretana.Data.Dtos;

namespace Teretana.App.Services;

public sealed class PdfReceiptService
{
    public string Generate(ReceiptData receipt, bool openAfterCreating = true)
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Racuni");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"{receipt.ReceiptNumber}.pdf");

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A5);
                page.Margin(28);
                page.DefaultTextStyle(x => x.FontSize(11));
                page.Header().Column(column =>
                {
                    column.Item().Text("DIGITALNA EVIDENCIJA TERETANE").Bold().FontSize(17).FontColor(Colors.Blue.Medium);
                    column.Item().Text("Potvrda o uplati članarine").FontSize(12);
                });
                page.Content().PaddingVertical(20).Column(column =>
                {
                    column.Spacing(8);
                    Row(column, "Broj računa", receipt.ReceiptNumber);
                    Row(column, "Član", receipt.MemberName);
                    Row(column, "Paket", receipt.PackageName);
                    Row(column, "Period", $"{receipt.StartDate:dd.MM.yyyy} - {receipt.EndDate:dd.MM.yyyy}");
                    Row(column, "Datum uplate", receipt.PaymentDate.ToString("dd.MM.yyyy HH:mm"));
                    column.Item().PaddingTop(8).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                    column.Item().PaddingTop(8).Text($"UKUPNO: {receipt.Amount:N2} KM").Bold().FontSize(16);
                    column.Item().PaddingTop(20).Text($"Uplatu evidentirao/la: {receipt.IssuedBy}").FontSize(9);
                });
                page.Footer().AlignCenter().Text("Račun je automatski generisan iz aplikacije.").FontSize(8).FontColor(Colors.Grey.Medium);
            });
        }).GeneratePdf(path);

        if (openAfterCreating)
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        return path;
    }

    public bool Delete(string receiptNumber)
    {
        try
        {
            var safeName = Path.GetFileName(receiptNumber);
            var path = Path.Combine(AppContext.BaseDirectory, "Racuni", $"{safeName}.pdf");
            if (File.Exists(path)) File.Delete(path);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    private static void Row(ColumnDescriptor column, string label, string value) =>
        column.Item().Row(row =>
        {
            row.RelativeItem(2).Text(label).SemiBold();
            row.RelativeItem(3).Text(value);
        });
}
