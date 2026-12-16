using System.Globalization;
using System.Text;
using Hotel.Domain.Models.Reporting;
using Hotel.Domain.Ports.Documents;

namespace Hotel.Infrastructure.Documents;

/// <summary>
/// The CSV writer. Plain code, no library. A cell that starts with =, +, - or @ gets a leading
/// apostrophe so a spreadsheet cannot run it as a formula.
/// </summary>
// ADAPTER for IReservationCsvExporter (port in Hotel.Domain.Ports).
public class CsvReservationExporter : IReservationCsvExporter
{
    public string Export(IEnumerable<ReservationReportLine> lines)
    {
        var sb = new StringBuilder("Code,Client,Email,Room,CheckIn,CheckOut,Nights,Total,Paid,Status\n");
        foreach (var line in lines)
            sb.AppendLine(string.Join(",",
                Csv(line.Code), Csv(line.ClientName), Csv(line.ClientEmail), Csv(line.RoomNumber),
                line.CheckIn.ToString("yyyy-MM-dd"), line.CheckOut.ToString("yyyy-MM-dd"), line.Nights,
                line.Total.ToString("0.00", CultureInfo.InvariantCulture),
                line.Paid.ToString("0.00", CultureInfo.InvariantCulture), line.Status));
        return sb.ToString();
    }

    private static string Csv(string? value)
    {
        var v = value ?? "";
        if (v.Length > 0 && "=+-@".Contains(v[0])) v = "'" + v;
        return v.Contains(',') || v.Contains('"') ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
    }
}
