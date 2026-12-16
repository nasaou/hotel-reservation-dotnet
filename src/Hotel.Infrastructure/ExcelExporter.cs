using ClosedXML.Excel;
using Hotel.Application.Abstractions;
using Hotel.Domain.Reporting;

namespace Hotel.Infrastructure;

/// <summary>The Excel writer: the same columns as the CSV, built with ClosedXML.</summary>
public class ClosedXmlReservationExporter : IReservationExcelExporter
{
    public byte[] Export(IEnumerable<ReservationReportLine> lines)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Reservations");
        string[] h = { "Code", "Client", "Email", "Room", "Check-in", "Check-out", "Nights", "Total", "Paid", "Status" };
        for (var i = 0; i < h.Length; i++) ws.Cell(1, i + 1).SetValue(h[i]).Style.Font.Bold = true;

        var row = 2;
        foreach (var line in lines)
        {
            ws.Cell(row, 1).SetValue(line.Code);
            ws.Cell(row, 2).SetValue(line.ClientName);
            ws.Cell(row, 3).SetValue(line.ClientEmail);
            ws.Cell(row, 4).SetValue(line.RoomNumber);
            ws.Cell(row, 5).SetValue(line.CheckIn.ToString("yyyy-MM-dd"));
            ws.Cell(row, 6).SetValue(line.CheckOut.ToString("yyyy-MM-dd"));
            ws.Cell(row, 7).SetValue(line.Nights);
            ws.Cell(row, 8).SetValue(line.Total);
            ws.Cell(row, 9).SetValue(line.Paid);
            ws.Cell(row, 10).SetValue(line.Status.ToString());
            row++;
        }

        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
