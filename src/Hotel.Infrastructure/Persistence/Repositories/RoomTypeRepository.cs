using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure.Persistence.Repositories;

// ADAPTER for IRoomTypeRepository (port in Hotel.Domain.Ports).
public class RoomTypeRepository(HotelDbContext db) : IRoomTypeRepository
{
    public Task<List<RoomType>> ListAsync(CancellationToken ct = default) =>
        db.RoomTypes.OrderBy(t => t.Name).ToListAsync(ct);

    public Task<RoomType?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.RoomTypes.FirstOrDefaultAsync(t => t.Id == id, ct);

    public Task<RoomType?> GetByNameAsync(string name, CancellationToken ct = default) =>
        db.RoomTypes.FirstOrDefaultAsync(t => t.Name.ToLower() == name.ToLower(), ct);

    public async Task AddAsync(RoomType type, CancellationToken ct = default) =>
        await db.RoomTypes.AddAsync(type, ct);
}
