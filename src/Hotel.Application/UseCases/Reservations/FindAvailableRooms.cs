using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Ports.Persistence;

namespace Hotel.Application.UseCases.Reservations;

/// <summary>
/// "Which rooms can I have for these dates?" The availability question is answered by two
/// ports: the reservation one knows which rooms are taken, the room one knows what is left.
/// </summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class FindAvailableRooms(IReservationRepository reservations, IRoomRepository rooms)
{
    public async Task<List<Room>> CallAsync(StayPeriod period, int? roomTypeId = null, int guests = 1,
        CancellationToken ct = default)
    {
        var busy = await reservations.GetBusyRoomIdsAsync(period, ct);
        return await rooms.SearchActiveAsync(roomTypeId, guests, busy, ct);
    }
}
