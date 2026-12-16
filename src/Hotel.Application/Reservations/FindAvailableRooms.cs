using Hotel.Application.Abstractions;
using Hotel.Domain.Inventory;
using Hotel.Domain.Inventory.Ports;
using Hotel.Domain.Reservations;
using Hotel.Domain.Reservations.Ports;

namespace Hotel.Application.Reservations;

/// <summary>
/// "Which rooms can I have for these dates?" The availability question is answered by two
/// ports: the reservation one knows which rooms are taken, the room one knows what is left.
/// </summary>
public class FindAvailableRooms(IReservationRepository reservations, IRoomRepository rooms)
{
    public async Task<List<Room>> CallAsync(StayPeriod period, int? roomTypeId = null, int guests = 1,
        CancellationToken ct = default)
    {
        var busy = await reservations.GetBusyRoomIdsAsync(period, ct);
        return await rooms.SearchActiveAsync(roomTypeId, guests, busy, ct);
    }
}
