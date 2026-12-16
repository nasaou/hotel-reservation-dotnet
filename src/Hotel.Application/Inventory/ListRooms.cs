using Hotel.Domain.Inventory;
using Hotel.Domain.Inventory.Ports;

namespace Hotel.Application.Inventory;

public class ListRooms(IRoomRepository rooms)
{
    public Task<List<Room>> CallAsync(CancellationToken ct = default) => rooms.ListAllAsync(ct);
}
