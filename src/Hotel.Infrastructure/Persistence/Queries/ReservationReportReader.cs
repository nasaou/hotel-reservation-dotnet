using Hotel.Domain.Models.Reporting;
using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Ports.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure.Persistence.Queries;

/// <summary>
/// Turns reservations into flat export rows. It reuses the same filter and sort as the back
/// office, so the file matches what the screen shows.
/// </summary>
// ADAPTER for IReservationReportReader (port in Hotel.Domain.Ports).
public class ReservationReportReader(HotelDbContext db) : IReservationReportReader
{
    public async Task<IReadOnlyList<ReservationReportLine>> LinesAsync(ReservationQuery query,
        CancellationToken ct = default)
    {
        var rows = await ReservationQueries.Base(db, query).AsNoTracking().AsSplitQuery().ToListAsync(ct);
        return rows.Select(r => new ReservationReportLine(
            r.CodeValue, r.Client?.FullName ?? "", r.Client?.Email ?? "", r.Room?.Number ?? "",
            r.CheckIn, r.CheckOut, r.Nights, r.TotalPrice, r.Payments.Sum(p => p.Amount), r.Status)).ToList();
    }
}
