using Hotel.Domain.Models.Inventory;

namespace Hotel.Domain.Ports.Persistence;

/// <summary>
/// One port per aggregate: every room read and write the use cases need lives here, including
/// the availability query the booking flow runs (active rooms, right capacity, not taken).
/// </summary>
// PORT (outbound): the domain says what it needs; an adapter in Hotel.Infrastructure provides it.
public interface IRoomRepository
{
    Task<Room?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Room?> GetByNumberAsync(string number, CancellationToken ct = default);
    Task<List<Room>> ListAllAsync(CancellationToken ct = default);

    Task<List<Room>> SearchActiveAsync(int? roomTypeId, int minCapacity,
        IReadOnlyCollection<int> excludeRoomIds, CancellationToken ct = default);

    Task AddAsync(Room room, CancellationToken ct = default);
}
