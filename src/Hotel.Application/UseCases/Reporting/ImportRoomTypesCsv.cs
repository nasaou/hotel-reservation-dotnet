using Hotel.Application.UseCases.Inventory;
using Hotel.Domain.Ports.Documents;
using Hotel.Domain;

namespace Hotel.Application.UseCases.Reporting;

/// <summary>How a CSV import ended: what went in, what was already there, and the bad lines.</summary>
public record ImportResult(int Added, int Skipped, IReadOnlyList<string> Errors);

/// <summary>
/// Importing room types from a CSV file. The file is read by the adapter; every good row goes
/// through the same use case as a manual entry, so a row cannot skip the rules.
/// </summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class ImportRoomTypesCsv(IRoomTypeCsvReader reader, AddRoomType addRoomType)
{
    public async Task<ImportResult> CallAsync(string csv, CancellationToken ct = default)
    {
        var file = reader.Read(csv);
        var added = 0;
        var skipped = 0;
        var errors = new List<string>(file.Errors);

        foreach (var row in file.Rows)
        {
            try
            {
                await addRoomType.CallAsync(row.Name, row.Description, row.Price, row.Capacity, null, ct);
                added++;
            }
            catch (RuleViolation) { skipped++; }                       // already exists
            catch (InvalidRequest e) { errors.Add($"Line {row.Line}: {e.Message}"); }
        }

        return new ImportResult(added, skipped, errors);
    }
}
