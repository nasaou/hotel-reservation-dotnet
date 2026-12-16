using Hotel.Domain.Models.Inventory;

namespace Hotel.Domain.Ports.Persistence;

/// <summary>
/// One port per aggregate: every room type read and write the use cases need lives here, so
/// there is exactly one adapter for the room types table.
/// </summary>
// PORT (outbound): the domain says what it needs; an adapter in Hotel.Infrastructure provides it.
public interface IRoomTypeRepository
{
    Task<List<RoomType>> ListAsync(CancellationToken ct = default);
    Task<RoomType?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<RoomType?> GetByNameAsync(string name, CancellationToken ct = default);
    Task AddAsync(RoomType type, CancellationToken ct = default);
}
