using Hotel.Domain.Reporting;

namespace Hotel.Application.Abstractions;

/// <summary>Reservations to an Excel workbook, through a port so the use case never names a library.</summary>
public interface IReservationExcelExporter
{
    byte[] Export(IEnumerable<ReservationReportLine> lines);
}
