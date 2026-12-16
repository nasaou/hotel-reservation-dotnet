using Hotel.Domain.Ports.Persistence;
using Hotel.Domain;

namespace Hotel.Application.UseCases.Inventory;

/// <summary>Take a room out of service, or put it back. Existing reservations are not touched.</summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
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
