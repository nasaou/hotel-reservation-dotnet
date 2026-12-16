namespace Hotel.Domain.Inventory.Ports;

/// <summary>
/// One port per aggregate: every room type read and write the use cases need lives here, so
/// there is exactly one adapter for the room types table.
/// </summary>
public interface IRoomTypeRepository
{
    Task<List<RoomType>> ListAsync(CancellationToken ct = default);
    Task<RoomType?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<RoomType?> GetByNameAsync(string name, CancellationToken ct = default);
    Task AddAsync(RoomType type, CancellationToken ct = default);
}
