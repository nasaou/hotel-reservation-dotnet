using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Ports.Persistence;

namespace Hotel.Application.UseCases.Inventory;

/// <summary>What the back office shows in the rooms tab: the room types and the rooms.</summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class ListRoomTypes(IRoomTypeRepository types)
{
    public Task<List<RoomType>> CallAsync(CancellationToken ct = default) => types.ListAsync(ct);
}
