using Hotel.Domain.Inventory;
using Hotel.Domain.Inventory.Ports;

namespace Hotel.Application.Inventory;

/// <summary>What the back office shows in the rooms tab: the room types and the rooms.</summary>
public class ListRoomTypes(IRoomTypeRepository types)
{
    public Task<List<RoomType>> CallAsync(CancellationToken ct = default) => types.ListAsync(ct);
}
