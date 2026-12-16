using Hotel.Domain;
using Hotel.Domain.Reservations;
using Hotel.Domain.Reservations.Ports;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure;

/// <summary>
/// The only adapter for the reservations table. Booking, back office and dashboard all read
/// through here. The overlap predicate exists once in the domain
/// (<see cref="StayPeriod.Overlaps"/>); this class is its SQL translation, and a test pins the
/// two together because EF cannot translate the domain method itself.
/// </summary>
public class ReservationRepository(HotelDbContext db) : IReservationRepository
{
    public async Task AddAsync(Reservation reservation, CancellationToken ct = default) =>
        await db.Reservations.AddAsync(reservation, ct);

    public Task<Reservation?> GetAsync(int id, CancellationToken ct = default) =>
        db.Reservations.Include(r => r.Room).ThenInclude(x => x!.RoomType).Include(r => r.Client).Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<List<Reservation>> ListByClientAsync(int clientId, CancellationToken ct = default) =>
        db.Reservations.Include(r => r.Room).ThenInclude(x => x!.RoomType)
            .Where(r => r.ClientId == clientId).OrderByDescending(r => r.CreatedAtUtc).ToListAsync(ct);

    public Task<List<int>> GetBusyRoomIdsAsync(StayPeriod period, CancellationToken ct = default) =>
        Overlapping(db.Reservations, period).Select(r => r.RoomId).Distinct().ToListAsync(ct);

    public Task<List<Reservation>> ListOverlappingAsync(StayPeriod period, CancellationToken ct = default) =>
        Overlapping(db.Reservations.Include(r => r.Payments).Include(r => r.Room), period).ToListAsync(ct);

    public Task<Page<Reservation>> SearchAsync(ReservationQuery query, int page, int pageSize, CancellationToken ct = default)
        => Base(query).AsSplitQuery().ToPagedAsync(page, pageSize, ct);

    public Task<List<Reservation>> ListAsync(ReservationQuery query, CancellationToken ct = default)
        => Base(query).AsSplitQuery().ToListAsync(ct);

    /// <summary>
    /// The SQL form of <see cref="StayPeriod.Overlaps"/>: check-in before the other check-out
    /// and the other check-in before this check-out. A cancelled stay holds no room.
    /// </summary>
    private static IQueryable<Reservation> Overlapping(IQueryable<Reservation> q, StayPeriod period) =>
        q.Where(r => r.Status != ReservationStatus.Cancelled
                     && r.Period.CheckIn < period.CheckOut && period.CheckIn < r.Period.CheckOut);

    private IQueryable<Reservation> Base(ReservationQuery f)
    {
        var q = db.Reservations.Include(r => r.Client).Include(r => r.Room).ThenInclude(x => x!.RoomType)
                  .Include(r => r.Payments).AsQueryable();
        if (f.Status != null) q = q.Where(r => r.Status == f.Status);
        if (f.From != null) q = q.Where(r => r.Period.CheckOut > f.From);
        if (f.To != null) q = q.Where(r => r.Period.CheckIn < f.To);
        if (!string.IsNullOrWhiteSpace(f.Text))
        {
            var t = f.Text.Trim().ToLower();
            q = q.Where(r => r.CodeValue.ToLower().Contains(t) || r.Client!.FullName.ToLower().Contains(t)
                             || r.Client.Email.ToLower().Contains(t) || r.Room!.Number.Contains(t));
        }
        // Sorting by price is intentionally not offered: SQLite cannot ORDER BY decimal.
        return (f.SortBy.ToLowerInvariant(), f.Descending) switch
        {
            ("code", false) => q.OrderBy(r => r.CodeValue), ("code", true) => q.OrderByDescending(r => r.CodeValue),
            ("client", false) => q.OrderBy(r => r.Client!.FullName), ("client", true) => q.OrderByDescending(r => r.Client!.FullName),
            ("status", false) => q.OrderBy(r => r.Status), ("status", true) => q.OrderByDescending(r => r.Status),
            (_, true) => q.OrderByDescending(r => r.Period.CheckIn), _ => q.OrderBy(r => r.Period.CheckIn)
        };
    }
}
