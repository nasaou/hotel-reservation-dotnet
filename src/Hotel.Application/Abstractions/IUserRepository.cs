using Hotel.Domain;

namespace Hotel.Application.Abstractions;

public interface IUserRepository
{
    Task<AppUser?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<AppUser?> GetByIdAsync(int id, CancellationToken ct = default);
    Task AddAsync(AppUser user, CancellationToken ct = default);
    void Remove(AppUser user);
    Task<PagedResult<AppUser>> SearchAsync(string? text, int page, int pageSize, CancellationToken ct = default);

    /// Counted in the database, not by paging through users.
    Task<int> CountAdminsAsync(CancellationToken ct = default);
}
