using Hotel.Domain.Models.Staff;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain;
using Hotel.Infrastructure.Persistence.Queries;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure.Persistence.Repositories;

// ADAPTER for IUserRepository (port in Hotel.Domain.Ports).
public class UserRepository(HotelDbContext db) : IUserRepository
{
    public Task<AppUser?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<AppUser?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public async Task AddAsync(AppUser user, CancellationToken ct = default) =>
        await db.Users.AddAsync(user, ct);

    public void Remove(AppUser user) => db.Users.Remove(user);

    public Task<Page<AppUser>> SearchAsync(string? text, int page, int pageSize, CancellationToken ct = default)
    {
        var q = db.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(text))
        {
            var t = text.Trim().ToLower();
            q = q.Where(u => u.Email.ToLower().Contains(t) || u.FullName.ToLower().Contains(t));
        }
        return q.OrderBy(u => u.FullName).ToPagedAsync(page, pageSize, ct);
    }

    public Task<int> CountAdminsAsync(CancellationToken ct = default) =>
        db.Users.CountAsync(u => u.Role == UserRole.Admin, ct);
}
