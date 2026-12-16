using Hotel.Domain.Models.Staff;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain.Ports.Platform;

namespace Hotel.Application.UseCases.Staff;

/// <summary>Signing in to the back office.</summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class SignInStaff(IUserRepository users, IPasswordHasher hasher)
{
    public async Task<AppUser?> CallAsync(string email, string password, CancellationToken ct = default)
    {
        var user = await users.GetByEmailAsync((email ?? "").Trim().ToLowerInvariant(), ct);
        return user != null && hasher.Verify(password ?? "", user.PasswordHash) ? user : null;
    }
}
