using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure.Persistence.Repositories;

/// The only adapter for the rooms table: availability search for the booking flow,
/// and the catalogue reads the back office needs.
// ADAPTER for IRoomRepository (port in Hotel.Domain.Ports).
public class RoomRepository(HotelDbContext db) : IRoomRepository
{
    public Task<Room?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Rooms.Include(r => r.RoomType).FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<Room?> GetByNumberAsync(string number, CancellationToken ct = default) =>
        db.Rooms.Include(r => r.RoomType).FirstOrDefaultAsync(r => r.Number == number, ct);

    public Task<List<Room>> ListAllAsync(CancellationToken ct = default) =>
        db.Rooms.Include(r => r.RoomType).OrderBy(r => r.Number).ToListAsync(ct);

    public Task<List<Room>> SearchActiveAsync(int? roomTypeId, int minCapacity,
        IReadOnlyCollection<int> excludeRoomIds, CancellationToken ct = default) =>
        db.Rooms.Include(r => r.RoomType)
            .Where(r => r.IsActive && !excludeRoomIds.Contains(r.Id)
                        && (roomTypeId == null || r.RoomTypeId == roomTypeId)
                        && r.RoomType!.Capacity >= minCapacity)
            .OrderBy(r => r.RoomType!.PricePerNight).ThenBy(r => r.Number)
            .ToListAsync(ct);

    public async Task AddAsync(Room room, CancellationToken ct = default) =>
        await db.Rooms.AddAsync(room, ct);
}
