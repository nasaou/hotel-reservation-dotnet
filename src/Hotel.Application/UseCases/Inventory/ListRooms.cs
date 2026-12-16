using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Ports.Persistence;

namespace Hotel.Application.UseCases.Inventory;

// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class ListRooms(IRoomRepository rooms)
{
    public Task<List<Room>> CallAsync(CancellationToken ct = default) => rooms.ListAllAsync(ct);
}
