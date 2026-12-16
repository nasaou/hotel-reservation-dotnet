using Hotel.Domain.Models.Clients;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain.Ports.Platform;
using Hotel.Domain.Services;
using Hotel.Domain;

namespace Hotel.Application.UseCases.Clients;

/// <summary>
/// A client created by the staff, from the back office. It gets a random password hash, so the
/// account exists for the booking history but nobody can sign in until the guest registers.
/// </summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class CreateClient(IClientRepository clients, IPasswordHasher hasher, IUnitOfWork uow)
{
    public async Task<Client> CallAsync(string email, string fullName, string phone, CancellationToken ct = default)
    {
        var normalized = EmailAddress.Normalize(email);
        if (await clients.GetByEmailAsync(normalized, ct) != null)
            throw new RuleViolation("A client with this email already exists.");

        var client = Client.Register(normalized, fullName, phone, hasher.Hash(Guid.NewGuid().ToString("N")));
        await clients.AddAsync(client, ct);
        await uow.SaveChangesAsync(ct);
        return client;
    }
}
