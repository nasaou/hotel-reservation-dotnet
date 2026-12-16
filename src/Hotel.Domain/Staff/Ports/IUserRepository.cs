namespace Hotel.Domain.Staff.Ports;

/// <summary>
/// The only way in and out of the staff table. CountAdminsAsync is here because "the last
/// administrator cannot be deleted" is a rule that needs the count, and the aggregate cannot
/// count rows.
/// </summary>
public interface IUserRepository
{
    Task<AppUser?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<AppUser?> GetByIdAsync(int id, CancellationToken ct = default);
    Task AddAsync(AppUser user, CancellationToken ct = default);
    void Remove(AppUser user);
    Task<int> CountAdminsAsync(CancellationToken ct = default);
    Task<Page<AppUser>> SearchAsync(string? text, int page, int pageSize, CancellationToken ct = default);
}
