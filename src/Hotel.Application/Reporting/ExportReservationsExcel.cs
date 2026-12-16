using Hotel.Application.Abstractions;
using Hotel.Domain.Reservations;
using Hotel.Domain.Reporting.Ports;

namespace Hotel.Application.Reporting;

/// <summary>The reservation list as an Excel workbook. The workbook is built by the adapter.</summary>
public class ExportReservationsExcel(IReservationReportReader reader, IReservationExcelExporter exporter)
{
    public async Task<byte[]> CallAsync(ReservationQuery? query = null, CancellationToken ct = default)
    {
        var lines = await reader.LinesAsync(query ?? new ReservationQuery(), ct);
        return exporter.Export(lines);
    }
}
