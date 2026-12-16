using Hotel.Domain.Reporting;

namespace Hotel.Application.Abstractions;

/// <summary>Writes export rows as CSV text. A port so the use case never formats a file itself.</summary>
public interface IReservationCsvExporter
{
    string Export(IEnumerable<ReservationReportLine> lines);
}
