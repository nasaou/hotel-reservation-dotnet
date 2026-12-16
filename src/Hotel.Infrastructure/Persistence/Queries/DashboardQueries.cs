using Hotel.Domain.Models.Reporting;
using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Ports.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure.Persistence.Queries;

/// <summary>
/// The dashboard's read adapter. It answers with counts and small summaries and never hands an
/// aggregate back, so nothing downstream can change a stay by accident.
/// </summary>
// ADAPTER for IDashboardQueries (port in Hotel.Domain.Ports).
public class DashboardQueries(HotelDbContext db) : IDashboardQueries
{
    public Task<int> CountRoomsAsync(bool active, CancellationToken ct = default) =>
        db.Rooms.CountAsync(r => r.IsActive == active, ct);

    public async Task<List<StaySummary>> StaysOverlappingAsync(StayPeriod period, CancellationToken ct = default)
    {
        var rows = await ReservationQueries.Overlapping(db.Reservations.Include(r => r.Payments), period)
            .AsNoTracking().ToListAsync(ct);
        return rows.Select(ToSummary).ToList();
    }

    public async Task<List<StaySummary>> StaysWithStatusAsync(ReservationStatus status, CancellationToken ct = default)
    {
        var rows = await db.Reservations.Include(r => r.Payments).Where(r => r.Status == status)
            .AsNoTracking().ToListAsync(ct);
        return rows.Select(ToSummary).ToList();
    }

    public async Task<List<StaySummary>> AllStaysAsync(CancellationToken ct = default)
    {
        var rows = await db.Reservations.Include(r => r.Payments).AsNoTracking().ToListAsync(ct);
        return rows.Select(ToSummary).ToList();
    }

    public async Task<decimal> RevenueSinceAsync(DateTime sinceUtc, CancellationToken ct = default)
    {
        // SQLite keeps decimals as text, so the sum happens here and not in SQL.
        var amounts = await db.Payments.Where(p => p.PaidAtUtc >= sinceUtc).Select(p => p.Amount).ToListAsync(ct);
        return amounts.Sum();
    }

    private static StaySummary ToSummary(Reservation r) =>
        new(r.CodeValue, r.Status, r.CheckIn, r.CheckOut, r.Payments.Sum(p => p.Amount));
}
