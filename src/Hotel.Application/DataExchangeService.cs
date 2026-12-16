using System.Globalization;
using System.Text;
using Hotel.Application.Abstractions;
using Hotel.Domain.Reservations;
using Hotel.Domain.Reservations.Ports;

namespace Hotel.Application;

public record ImportResult(int Added, int Skipped, IReadOnlyList<string> Errors);

/// CSV export/import (plain code, no library) and Excel export (through a port).
public class DataExchangeService(IReservationRepository reservations, IReservationExcelExporter excel, CatalogService catalog)
{
    public async Task<string> ExportReservationsCsvAsync(ReservationQuery? query = null, CancellationToken ct = default)
    {
        var rows = await reservations.ListAsync(query ?? new ReservationQuery(), ct);
        var sb = new StringBuilder("Code,Client,Email,Room,CheckIn,CheckOut,Nights,Total,Paid,Status\n");
        foreach (var r in rows)
            sb.AppendLine(string.Join(",", Csv(r.Code.Value), Csv(r.Client?.FullName), Csv(r.Client?.Email),
                Csv(r.Room?.Number), r.CheckIn.ToString("yyyy-MM-dd"), r.CheckOut.ToString("yyyy-MM-dd"), r.Nights,
                r.TotalPrice.ToString("0.00", CultureInfo.InvariantCulture),
                r.AmountPaid.ToString("0.00", CultureInfo.InvariantCulture), r.Status));
        return sb.ToString();
    }

    public async Task<byte[]> ExportReservationsExcelAsync(ReservationQuery? query = null, CancellationToken ct = default)
        => excel.Export(await reservations.ListAsync(query ?? new ReservationQuery(), ct));

    /// CSV columns: name,description,price,capacity. Bad lines are reported, good lines are still imported.
    public async Task<ImportResult> ImportRoomTypesCsvAsync(string csv, CancellationToken ct = default)
    {
        int added = 0, skipped = 0; var errors = new List<string>();
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (var i = 0; i < lines.Length; i++)
        {
            if (i == 0 && lines[0].StartsWith("name", StringComparison.OrdinalIgnoreCase)) continue;
            var f = SplitCsvLine(lines[i]);
            if (f.Count < 4 || !decimal.TryParse(f[2], NumberStyles.Number, CultureInfo.InvariantCulture, out var price)
                            || !int.TryParse(f[3], out var cap))
            { errors.Add($"Line {i + 1}: expected name,description,price,capacity"); continue; }
            try { await catalog.AddTypeAsync(f[0], f[1], price, cap, null, ct); added++; }
            catch (InvalidOperationException) { skipped++; }                       // already exists
            catch (ArgumentException e) { errors.Add($"Line {i + 1}: {e.Message}"); }
        }
        return new ImportResult(added, skipped, errors);
    }

    private static string Csv(string? v)
    {
        v ??= "";
        if (v.Length > 0 && "=+-@".Contains(v[0])) v = "'" + v;        // stop spreadsheet formula injection
        return v.Contains(',') || v.Contains('"') ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
    }

    private static List<string> SplitCsvLine(string line)
    {
        var res = new List<string>(); var cur = new StringBuilder(); var q = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (q) { if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; } else if (c == '"') q = false; else cur.Append(c); }
            else if (c == '"') q = true; else if (c == ',') { res.Add(cur.ToString().Trim()); cur.Clear(); } else cur.Append(c);
        }
        res.Add(cur.ToString().Trim()); return res;
    }
}
