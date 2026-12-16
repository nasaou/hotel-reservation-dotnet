using Hotel.Domain.Models.Staff;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain.Ports.Platform;
using Hotel.Domain.Services;
using Hotel.Domain;

namespace Hotel.Application.UseCases.Staff;

/// <summary>
/// Adding an employee. The password policy is the domain's, the hash comes from the port, and
/// the email has to be free before the account is created.
/// </summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class CreateStaff(IUserRepository users, IPasswordHasher hasher, IUnitOfWork uow)
{
    public async Task<AppUser> CallAsync(string email, string fullName, string password, UserRole role,
        CancellationToken ct = default)
    {
        PasswordPolicy.EnsureAcceptable(password);
        var normalized = EmailAddress.Normalize(email);
        if (await users.GetByEmailAsync(normalized, ct) != null)
            throw new RuleViolation("An employee with this email already exists.");

        var user = AppUser.Create(normalized, fullName, hasher.Hash(password), role);
        await users.AddAsync(user, ct);
        await uow.SaveChangesAsync(ct);
        return user;
    }
}
