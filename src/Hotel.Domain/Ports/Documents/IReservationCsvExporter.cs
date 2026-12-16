using Hotel.Domain.Models.Reporting;

namespace Hotel.Domain.Ports.Documents;

/// <summary>Writes export rows as CSV text. A port so the use case never formats a file itself.</summary>
// PORT (outbound): the domain says what it needs; an adapter in Hotel.Infrastructure provides it.
public interface IReservationCsvExporter
{
    string Export(IEnumerable<ReservationReportLine> lines);
}
