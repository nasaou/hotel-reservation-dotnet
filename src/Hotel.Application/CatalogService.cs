using Hotel.Application.Abstractions;
using Hotel.Domain;

namespace Hotel.Application;

/// Room types (prices, images) and rooms (availability switch).
public class CatalogService(IRoomTypeRepository types, IRoomRepository rooms, IUnitOfWork uow)
{
    public Task<List<RoomType>> ListTypesAsync(CancellationToken ct = default) => types.ListAsync(ct);
    public Task<List<Room>> ListRoomsAsync(CancellationToken ct = default) => rooms.ListAllAsync(ct);

    public async Task<RoomType> AddTypeAsync(string name, string description, decimal price, int capacity,
        string? imagePath = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.");
        if (price <= 0) throw new ArgumentException("Price must be positive.");
        if (capacity < 1) throw new ArgumentException("Capacity must be at least 1.");
        if (await types.GetByNameAsync(name.Trim(), ct) != null) throw new InvalidOperationException("Room type already exists.");
        var t = new RoomType { Name = name.Trim(), Description = description.Trim(), PricePerNight = price, Capacity = capacity, ImagePath = imagePath };
        await types.AddAsync(t, ct);
        await uow.SaveChangesAsync(ct);
        return t;
    }

    public async Task UpdatePriceAsync(int typeId, decimal price, CancellationToken ct = default)
    {
        if (price <= 0) throw new ArgumentException("Price must be positive.");
        var t = await types.GetByIdAsync(typeId, ct) ?? throw new ArgumentException("Unknown room type.");
        t.PricePerNight = price;
        await uow.SaveChangesAsync(ct);
    }

    public async Task<Room> AddRoomAsync(string number, int typeId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(number)) throw new ArgumentException("Room number is required.");
        if (await types.GetByIdAsync(typeId, ct) == null) throw new ArgumentException("Unknown room type.");
        if (await rooms.GetByNumberAsync(number.Trim(), ct) != null) throw new InvalidOperationException("Room number already exists.");
        var r = new Room { Number = number.Trim(), RoomTypeId = typeId };
        await rooms.AddAsync(r, ct);
        await uow.SaveChangesAsync(ct);
        return r;
    }

    /// Take a room out of service (or back in). Existing reservations are not touched.
    public async Task SetRoomActiveAsync(string number, bool active, CancellationToken ct = default)
    {
        var r = await rooms.GetByNumberAsync(number.Trim(), ct) ?? throw new ArgumentException("Unknown room.");
        r.IsActive = active;
        await uow.SaveChangesAsync(ct);
    }
}
