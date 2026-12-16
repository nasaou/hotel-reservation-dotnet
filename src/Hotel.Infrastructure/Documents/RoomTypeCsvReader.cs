using System.Globalization;
using System.Text;
using Hotel.Domain.Ports.Documents;

namespace Hotel.Infrastructure.Documents;

/// <summary>
/// The room type CSV format: name,description,price,capacity, with the first line optionally a
/// header. Lines that do not parse are reported with their number and skipped; what the numbers
/// mean is decided by the use case, not here.
/// </summary>
// ADAPTER for IRoomTypeCsvReader (port in Hotel.Domain.Ports).
public class RoomTypeCsvReader : IRoomTypeCsvReader
{
    public CsvRoomTypeFile Read(string csv)
    {
        var rows = new List<CsvRoomTypeRow>();
        var errors = new List<string>();
        var lines = (csv ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        for (var i = 0; i < lines.Length; i++)
        {
            if (i == 0 && lines[0].StartsWith("name", StringComparison.OrdinalIgnoreCase)) continue;
            var f = SplitCsvLine(lines[i]);
            if (f.Count < 4
                || !decimal.TryParse(f[2], NumberStyles.Number, CultureInfo.InvariantCulture, out var price)
                || !int.TryParse(f[3], out var capacity))
            {
                errors.Add($"Line {i + 1}: expected name,description,price,capacity");
                continue;
            }
            rows.Add(new CsvRoomTypeRow(i + 1, f[0], f[1], price, capacity));
        }

        return new CsvRoomTypeFile(rows, errors);
    }

    private static List<string> SplitCsvLine(string line)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else current.Append(c);
            }
            else if (c == '"') quoted = true;
            else if (c == ',') { result.Add(current.ToString().Trim()); current.Clear(); }
            else current.Append(c);
        }
        result.Add(current.ToString().Trim());
        return result;
    }
}
