using Hotel.Application;
using Hotel.Application.Abstractions;
using Hotel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure;

/// The only adapter for the reservations table. Booking, back office and dashboard all read
/// through here, and the overlap predicate exists once, in Overlapping().
public class ReservationRepository(HotelDbContext db) : IReservationRepository
{
    public async Task AddAsync(Reservation reservation, CancellationToken ct = default) =>
        await db.Reservations.AddAsync(reservation, ct);

    public Task<Reservation?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Reservations.Include(r => r.Room).ThenInclude(x => x!.RoomType).Include(r => r.Client).Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<List<Reservation>> ListByClientAsync(int clientId, CancellationToken ct = default) =>
        db.Reservations.Include(r => r.Room).ThenInclude(x => x!.RoomType)
            .Where(r => r.ClientId == clientId).OrderByDescending(r => r.CreatedAtUtc).ToListAsync(ct);

    public Task<List<int>> GetBusyRoomIdsAsync(DateOnly checkIn, DateOnly checkOut, CancellationToken ct = default) =>
        Overlapping(db.Reservations, checkIn, checkOut).Select(r => r.RoomId).Distinct().ToListAsync(ct);

    public Task<List<Reservation>> ListActiveOverlappingAsync(DateOnly from, DateOnly to, CancellationToken ct = default) =>
        Overlapping(db.Reservations.Include(r => r.Payments).Include(r => r.Room), from, to).ToListAsync(ct);

    public Task<PagedResult<Reservation>> SearchAsync(ReservationFilter filter, int page, int pageSize, CancellationToken ct = default)
        => Base(filter).AsSplitQuery().ToPagedAsync(page, pageSize, ct);

    public Task<List<Reservation>> ListAsync(ReservationFilter filter, CancellationToken ct = default)
        => Base(filter).AsSplitQuery().ToListAsync(ct);

    /// The single runtime copy of the overlap rule. It mirrors StayRules.Overlaps
    /// (check-in < other check-out AND other check-in < check-out); a test pins the two together,
    /// because EF cannot translate the domain method into SQL.
    private static IQueryable<Reservation> Overlapping(IQueryable<Reservation> q, DateOnly from, DateOnly to) =>
        q.Where(r => r.Status != ReservationStatus.Cancelled && r.CheckIn < to && from < r.CheckOut);

    private IQueryable<Reservation> Base(ReservationFilter f)
    {
        var q = db.Reservations.Include(r => r.Client).Include(r => r.Room).ThenInclude(x => x!.RoomType)
                  .Include(r => r.Payments).AsQueryable();
        if (f.Status != null) q = q.Where(r => r.Status == f.Status);
        if (f.From != null) q = q.Where(r => r.CheckOut > f.From);
        if (f.To != null) q = q.Where(r => r.CheckIn < f.To);
        if (!string.IsNullOrWhiteSpace(f.Text))
        {
            var t = f.Text.Trim().ToLower();
            q = q.Where(r => r.Code.ToLower().Contains(t) || r.Client!.FullName.ToLower().Contains(t)
                             || r.Client.Email.ToLower().Contains(t) || r.Room!.Number.Contains(t));
        }
        // Sorting by price is intentionally not offered: SQLite cannot ORDER BY decimal.
        return (f.SortBy.ToLowerInvariant(), f.Descending) switch
        {
            ("code", false) => q.OrderBy(r => r.Code), ("code", true) => q.OrderByDescending(r => r.Code),
            ("client", false) => q.OrderBy(r => r.Client!.FullName), ("client", true) => q.OrderByDescending(r => r.Client!.FullName),
            ("status", false) => q.OrderBy(r => r.Status), ("status", true) => q.OrderByDescending(r => r.Status),
            (_, true) => q.OrderByDescending(r => r.CheckIn), _ => q.OrderBy(r => r.CheckIn)
        };
    }
}
