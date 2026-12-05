using Hotel.Application;
using Hotel.Application.Abstractions;
using Hotel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure;

internal static class PagingExtensions
{
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> q, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 1000);
        var total = await q.CountAsync(ct);
        var items = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<T>(items, total, page, pageSize);
    }
}

public class UserRepository(HotelDbContext db) : IUserRepository
{
    public Task<AppUser?> GetByEmailAsync(string email, CancellationToken ct = default) => db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
    public Task<AppUser?> GetByIdAsync(int id, CancellationToken ct = default) => db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
    public async Task AddAsync(AppUser user, CancellationToken ct = default) => await db.Users.AddAsync(user, ct);
    public void Remove(AppUser user) => db.Users.Remove(user);
    public Task<PagedResult<AppUser>> SearchAsync(string? text, int page, int pageSize, CancellationToken ct = default)
    {
        var q = db.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(text)) { var t = text.Trim().ToLower(); q = q.Where(u => u.Email.ToLower().Contains(t) || u.FullName.ToLower().Contains(t)); }
        return q.OrderBy(u => u.FullName).ToPagedAsync(page, pageSize, ct);
    }
}

public class ClientQueries(HotelDbContext db) : IClientQueries
{
    public Task<bool> HasReservationsAsync(int clientId, CancellationToken ct = default) => db.Reservations.AnyAsync(r => r.ClientId == clientId, ct);
    public Task<PagedResult<Client>> SearchAsync(string? text, int page, int pageSize, CancellationToken ct = default)
    {
        var q = db.Clients.AsQueryable();
        if (!string.IsNullOrWhiteSpace(text)) { var t = text.Trim().ToLower(); q = q.Where(c => c.Email.ToLower().Contains(t) || c.FullName.ToLower().Contains(t) || c.Phone.Contains(t)); }
        return q.OrderBy(c => c.FullName).ToPagedAsync(page, pageSize, ct);
    }
}

public class RoomTypeRepository(HotelDbContext db) : IRoomTypeRepository
{
    public Task<List<RoomType>> ListAsync(CancellationToken ct = default) => db.RoomTypes.OrderBy(t => t.Name).ToListAsync(ct);
    public Task<RoomType?> GetByIdAsync(int id, CancellationToken ct = default) => db.RoomTypes.FirstOrDefaultAsync(t => t.Id == id, ct);
    public async Task AddAsync(RoomType type, CancellationToken ct = default) => await db.RoomTypes.AddAsync(type, ct);
    public Task<RoomType?> GetByNameAsync(string name, CancellationToken ct = default) => db.RoomTypes.FirstOrDefaultAsync(t => t.Name.ToLower() == name.ToLower(), ct);
}

public class RoomCatalog(HotelDbContext db) : IRoomCatalog
{
    public Task<List<Room>> ListAllAsync(CancellationToken ct = default) => db.Rooms.Include(r => r.RoomType).OrderBy(r => r.Number).ToListAsync(ct);
    public async Task AddAsync(Room room, CancellationToken ct = default) => await db.Rooms.AddAsync(room, ct);
    public Task<Room?> GetByNumberAsync(string number, CancellationToken ct = default) => db.Rooms.Include(r => r.RoomType).FirstOrDefaultAsync(r => r.Number == number, ct);
}

public class PaymentRepository(HotelDbContext db) : IPaymentRepository
{
    public async Task AddAsync(Payment payment, CancellationToken ct = default) => await db.Payments.AddAsync(payment, ct);
    // SQLite cannot compare decimals/dates in SQL reliably, so filter after loading (payments are few).
    public async Task<List<Payment>> ListSinceAsync(DateTime sinceUtc, CancellationToken ct = default)
        => (await db.Payments.ToListAsync(ct)).Where(p => p.PaidAtUtc >= sinceUtc).ToList();
}

public class ReservationQueries(HotelDbContext db) : IReservationQueries
{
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
            q = q.Where(r => r.Code.ToLower().Contains(t) || r.Client!.FullName.ToLower().Contains(t) || r.Client.Email.ToLower().Contains(t) || r.Room!.Number.Contains(t));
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

    public Task<PagedResult<Reservation>> SearchAsync(ReservationFilter filter, int page, int pageSize, CancellationToken ct = default)
        => Base(filter).AsSplitQuery().ToPagedAsync(page, pageSize, ct);
    public Task<List<Reservation>> ListAsync(ReservationFilter filter, CancellationToken ct = default)
        => Base(filter).AsSplitQuery().ToListAsync(ct);
    public Task<List<Reservation>> ListActiveOverlappingAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
        => db.Reservations.Include(r => r.Payments).Include(r => r.Room)
             .Where(r => r.Status != ReservationStatus.Cancelled && r.CheckIn < to && from < r.CheckOut).ToListAsync(ct);
}
