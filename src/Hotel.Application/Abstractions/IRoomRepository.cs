using Hotel.Domain;

namespace Hotel.Application.Abstractions;

/// One port per aggregate: every room read and write the use cases need lives here,
/// so there is exactly one adapter for the rooms table.
public interface IRoomRepository
{
    Task<Room?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Room?> GetByNumberAsync(string number, CancellationToken ct = default);
    Task<List<Room>> ListAllAsync(CancellationToken ct = default);
    Task<List<Room>> SearchActiveAsync(int? roomTypeId, int minCapacity,
        IReadOnlyCollection<int> excludeRoomIds, CancellationToken ct = default);
    Task AddAsync(Room room, CancellationToken ct = default);
}
