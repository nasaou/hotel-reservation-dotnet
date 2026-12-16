using Hotel.Domain.Models.Reporting;
using Hotel.Domain.Models.Reservations;

namespace Hotel.Domain.Ports.Persistence;

/// <summary>
/// Reservations as export rows. The CSV and Excel writers work from these lines, so they never
/// see an aggregate and never touch the database themselves.
/// </summary>
// PORT (outbound): the domain says what it needs; an adapter in Hotel.Infrastructure provides it.
public interface IReservationReportReader
{
    Task<IReadOnlyList<ReservationReportLine>> LinesAsync(ReservationQuery query, CancellationToken ct = default);
}
