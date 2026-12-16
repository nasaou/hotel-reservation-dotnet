using Hotel.Domain.Models.Clients;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain.Ports.Platform;
using Hotel.Domain.Services;
using Hotel.Domain;

namespace Hotel.Application.UseCases.Clients;

/// <summary>
/// Signing up on the website. The email is normalized and unique, the password is checked
/// against the policy and hashed through the port; the client itself refuses a blank name.
/// </summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class RegisterClient(IClientRepository clients, IPasswordHasher hasher, IUnitOfWork uow)
{
    public async Task<Client> CallAsync(string email, string fullName, string phone, string password,
        CancellationToken ct = default)
    {
        PasswordPolicy.EnsureAcceptable(password);
        var normalized = EmailAddress.Normalize(email);
        if (await clients.GetByEmailAsync(normalized, ct) != null)
            throw new RuleViolation("An account with this email already exists.");

        var client = Client.Register(normalized, fullName, phone, hasher.Hash(password));
        await clients.AddAsync(client, ct);
        await uow.SaveChangesAsync(ct);
        return client;
    }
}
