using Hotel.Domain.Reservations;

namespace Hotel.Domain.Reporting.Ports;

/// <summary>
/// Reservations as export rows. The CSV and Excel writers work from these lines, so they never
/// see an aggregate and never touch the database themselves.
/// </summary>
public interface IReservationReportReader
{
    Task<IReadOnlyList<ReservationReportLine>> LinesAsync(ReservationQuery query, CancellationToken ct = default);
}
