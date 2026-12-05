using Hotel.Application.Abstractions;
using Hotel.Domain;

namespace Hotel.Application;

/// Back-office employees: create, sign in, list.
public class StaffService(IUserRepository users, IPasswordHasher hasher, IUnitOfWork uow)
{
    public async Task<AppUser> CreateAsync(string email, string fullName, string password, UserRole role,
        CancellationToken ct = default)
    {
        email = email.Trim().ToLowerInvariant();
        if (!email.Contains('@')) throw new ArgumentException("Invalid email.");
        if (password.Length < 8) throw new ArgumentException("Password must have at least 8 characters.");
        if (await users.GetByEmailAsync(email, ct) != null)
            throw new InvalidOperationException("An employee with this email already exists.");
        var u = new AppUser { Email = email, FullName = fullName.Trim(), Role = role, PasswordHash = hasher.Hash(password) };
        await users.AddAsync(u, ct);
        await uow.SaveChangesAsync(ct);
        return u;
    }

    public async Task<AppUser?> AuthenticateAsync(string email, string password, CancellationToken ct = default)
    {
        var u = await users.GetByEmailAsync(email.Trim().ToLowerInvariant(), ct);
        return u != null && hasher.Verify(password, u.PasswordHash) ? u : null;
    }

    public Task<PagedResult<AppUser>> SearchAsync(string? text, int page = 1, int pageSize = 20, CancellationToken ct = default)
        => users.SearchAsync(text, page, pageSize, ct);

    /// Deleting is allowed, but the last admin can never be removed.
    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var u = await users.GetByIdAsync(id, ct) ?? throw new ArgumentException("Unknown employee.");
        if (u.Role == UserRole.Admin)
        {
            var admins = (await users.SearchAsync(null, 1, 1000, ct)).Items.Count(x => x.Role == UserRole.Admin);
            if (admins <= 1) throw new InvalidOperationException("Cannot delete the last administrator.");
        }
        users.Remove(u);
        await uow.SaveChangesAsync(ct);
    }
}
