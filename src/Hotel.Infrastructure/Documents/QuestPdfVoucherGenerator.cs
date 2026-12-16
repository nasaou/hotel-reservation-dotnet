using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Ports.Documents;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Hotel.Infrastructure.Documents;

/// Booking voucher as a PDF with the reservation code encoded in a QR code.
// ADAPTER for IVoucherGenerator (port in Hotel.Domain.Ports).
public class QuestPdfVoucherGenerator(QrCoderGenerator qr) : IVoucherGenerator
{
    static QuestPdfVoucherGenerator() => QuestPDF.Settings.License = LicenseType.Community;

    public byte[] GeneratePdf(Reservation r, string guestName, string roomLabel)
    {
        var qrPng = qr.GeneratePng($"HOTEL-ISGI-AZLI|{r.Code}");
        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A5);
            page.Margin(30);
            page.DefaultTextStyle(t => t.FontSize(11));
            page.Header().Text("Hotel ISGI Azli - Booking voucher").FontSize(18).Bold();
            page.Content().PaddingVertical(15).Column(col =>
            {
                col.Spacing(6);
                col.Item().Text($"Reservation code: {r.Code}").Bold().FontSize(14);
                col.Item().Text($"Guest: {guestName}");
                col.Item().Text($"Room: {roomLabel}");
                col.Item().Text($"Check-in: {r.CheckIn:yyyy-MM-dd}");
                col.Item().Text($"Check-out: {r.CheckOut:yyyy-MM-dd} ({r.Nights} nights)");
                col.Item().Text($"Total: {r.TotalPrice:0.00}").Bold();
                col.Item().Text($"Status: {r.Status}");
                col.Item().PaddingTop(10).Width(130).Image(qrPng);
                col.Item().Text("Show this QR code at reception.").FontSize(9).Italic();
            });
        })).GeneratePdf();
    }
}
