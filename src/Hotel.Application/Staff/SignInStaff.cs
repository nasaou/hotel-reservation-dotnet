using Hotel.Application.Abstractions;
using Hotel.Domain.Staff;
using Hotel.Domain.Staff.Ports;

namespace Hotel.Application.Staff;

/// <summary>Signing in to the back office.</summary>
public class SignInStaff(IUserRepository users, IPasswordHasher hasher)
{
    public async Task<AppUser?> CallAsync(string email, string password, CancellationToken ct = default)
    {
        var user = await users.GetByEmailAsync((email ?? "").Trim().ToLowerInvariant(), ct);
        return user != null && hasher.Verify(password ?? "", user.PasswordHash) ? user : null;
    }
}
