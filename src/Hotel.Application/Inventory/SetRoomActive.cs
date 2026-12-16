using Hotel.Application.Abstractions;
using Hotel.Domain;
using Hotel.Domain.Inventory.Ports;

namespace Hotel.Application.Inventory;

/// <summary>Take a room out of service, or put it back. Existing reservations are not touched.</summary>
public class SetRoomActive(IRoomRepository rooms, IUnitOfWork uow)
{
    public async Task CallAsync(string number, bool active, CancellationToken ct = default)
    {
        var room = await rooms.GetByNumberAsync((number ?? "").Trim(), ct)
                   ?? throw new InvalidRequest("Unknown room.");
        if (active) room.PutBackInService();
        else room.TakeOutOfService();
        await uow.SaveChangesAsync(ct);
    }
}
