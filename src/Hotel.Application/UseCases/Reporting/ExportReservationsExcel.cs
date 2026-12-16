using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Ports.Documents;
using Hotel.Domain.Ports.Persistence;

namespace Hotel.Application.UseCases.Reporting;

/// <summary>The reservation list as an Excel workbook. The workbook is built by the adapter.</summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class ExportReservationsExcel(IReservationReportReader reader, IReservationExcelExporter exporter)
{
    public async Task<byte[]> CallAsync(ReservationQuery? query = null, CancellationToken ct = default)
    {
        var lines = await reader.LinesAsync(query ?? new ReservationQuery(), ct);
        return exporter.Export(lines);
    }
}
