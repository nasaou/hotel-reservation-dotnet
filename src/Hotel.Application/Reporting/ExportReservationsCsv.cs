using Hotel.Application.Abstractions;
using Hotel.Domain.Reservations;
using Hotel.Domain.Reporting.Ports;

namespace Hotel.Application.Reporting;

/// <summary>The reservation list as a CSV file. The text itself is written by the adapter.</summary>
public class ExportReservationsCsv(IReservationReportReader reader, IReservationCsvExporter exporter)
{
    public async Task<string> CallAsync(ReservationQuery? query = null, CancellationToken ct = default)
    {
        var lines = await reader.LinesAsync(query ?? new ReservationQuery(), ct);
        return exporter.Export(lines);
    }
}
