using Hotel.Domain.Models.Reservations;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure.Persistence.Queries;

/// <summary>
/// The reservation queries both adapters share: the back-office filter and the overlap window.
/// The overlap predicate is the SQL form of StayPeriod.Overlaps, and a test pins the two together
/// because EF cannot translate the domain method.
/// </summary>
internal static class ReservationQueries
{
    public static IQueryable<Reservation> Base(HotelDbContext db, ReservationQuery f)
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

    /// <summary>
    /// The SQL form of <see cref="StayPeriod.Overlaps"/>: check-in before the other check-out and
    /// the other check-in before this check-out. A cancelled stay holds no room.
    /// </summary>
    public static IQueryable<Reservation> Overlapping(IQueryable<Reservation> q, StayPeriod period) =>
        q.Where(r => r.Status != ReservationStatus.Cancelled
                     && r.Period.CheckIn < period.CheckOut && period.CheckIn < r.Period.CheckOut);
}
