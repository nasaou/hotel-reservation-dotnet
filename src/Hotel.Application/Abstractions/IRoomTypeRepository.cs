using Hotel.Domain;

namespace Hotel.Application.Abstractions;

public interface IRoomTypeRepository
{
    Task<List<RoomType>> ListAsync(CancellationToken ct = default);
    Task<RoomType?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<RoomType?> GetByNameAsync(string name, CancellationToken ct = default);
    Task AddAsync(RoomType type, CancellationToken ct = default);
}
