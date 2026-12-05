using Hotel.Application.Abstractions;
using Hotel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure;

public class RoomRepository(HotelDbContext db) : IRoomRepository
{
    public Task<Room?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Rooms.Include(r => r.RoomType).FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<List<Room>> SearchActiveAsync(int? roomTypeId, int minCapacity,
        IReadOnlyCollection<int> excludeRoomIds, CancellationToken ct = default) =>
        db.Rooms.Include(r => r.RoomType)
            .Where(r => r.IsActive && !excludeRoomIds.Contains(r.Id)
                        && (roomTypeId == null || r.RoomTypeId == roomTypeId)
                        && r.RoomType!.Capacity >= minCapacity)
            .OrderBy(r => r.RoomType!.PricePerNight).ThenBy(r => r.Number)
            .ToListAsync(ct);
}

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
        db.Reservations
            .Where(r => r.Status != ReservationStatus.Cancelled && r.CheckIn < checkOut && checkIn < r.CheckOut)
            .Select(r => r.RoomId).Distinct().ToListAsync(ct);
}

public class ClientRepository(HotelDbContext db) : IClientRepository
{
    public Task<Client?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        db.Clients.FirstOrDefaultAsync(c => c.Email == email, ct);
    public Task<Client?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Clients.FirstOrDefaultAsync(c => c.Id == id, ct);
    public async Task AddAsync(Client client, CancellationToken ct = default) =>
        await db.Clients.AddAsync(client, ct);
    public void Remove(Client client) => db.Clients.Remove(client);
}

public class EfUnitOfWork(HotelDbContext db) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
