using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain;

namespace Hotel.Application.UseCases.Inventory;

/// <summary>
/// Adding a room to the hotel. The room refuses a blank number; this use case adds the two
/// rules that need the tables, "that room type exists" and "that number is already used".
/// </summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class AddRoom(IRoomRepository rooms, IRoomTypeRepository types, IUnitOfWork uow)
{
    public async Task<Room> CallAsync(string number, int roomTypeId, CancellationToken ct = default)
    {
        var room = Room.Create(number, roomTypeId);
        if (await types.GetByIdAsync(roomTypeId, ct) == null)
            throw new InvalidRequest("Unknown room type.");
        if (await rooms.GetByNumberAsync(room.Number, ct) != null)
            throw new RuleViolation("Room number already exists.");
        await rooms.AddAsync(room, ct);
        await uow.SaveChangesAsync(ct);
        return room;
    }
}
