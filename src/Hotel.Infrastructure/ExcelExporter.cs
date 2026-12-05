using ClosedXML.Excel;
using Hotel.Application;
using Hotel.Application.Abstractions;
using Hotel.Domain;

namespace Hotel.Infrastructure;

public class ClosedXmlReservationExporter : IReservationExcelExporter
{
    public byte[] Export(IEnumerable<Reservation> reservations)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Reservations");
        string[] h = { "Code", "Client", "Email", "Room", "Check-in", "Check-out", "Nights", "Total", "Paid", "Status" };
        for (var i = 0; i < h.Length; i++) ws.Cell(1, i + 1).SetValue(h[i]).Style.Font.Bold = true;
        var row = 2;
        foreach (var r in reservations)
        {
            ws.Cell(row, 1).SetValue(r.Code); ws.Cell(row, 2).SetValue(r.Client?.FullName ?? "");
            ws.Cell(row, 3).SetValue(r.Client?.Email ?? ""); ws.Cell(row, 4).SetValue(r.Room?.Number ?? "");
            ws.Cell(row, 5).SetValue(r.CheckIn.ToString("yyyy-MM-dd")); ws.Cell(row, 6).SetValue(r.CheckOut.ToString("yyyy-MM-dd"));
            ws.Cell(row, 7).SetValue(r.Nights); ws.Cell(row, 8).SetValue(r.TotalPrice);
            ws.Cell(row, 9).SetValue(ReservationAdminService.Paid(r)); ws.Cell(row, 10).SetValue(r.Status.ToString());
            row++;
        }
        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream(); wb.SaveAs(ms); return ms.ToArray();
    }
}
