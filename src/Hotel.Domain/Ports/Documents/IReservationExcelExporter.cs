using Hotel.Domain.Models.Reporting;

namespace Hotel.Domain.Ports.Documents;

/// <summary>Reservations to an Excel workbook, through a port so the use case never names a library.</summary>
// PORT (outbound): the domain says what it needs; an adapter in Hotel.Infrastructure provides it.
public interface IReservationExcelExporter
{
    byte[] Export(IEnumerable<ReservationReportLine> lines);
}
