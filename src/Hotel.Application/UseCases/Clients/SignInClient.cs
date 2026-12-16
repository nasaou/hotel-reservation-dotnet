using Hotel.Domain.Models.Clients;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain.Ports.Platform;

namespace Hotel.Application.UseCases.Clients;

/// <summary>Signing in on the website. A wrong email and a wrong password look the same from here.</summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class SignInClient(IClientRepository clients, IPasswordHasher hasher)
{
    public async Task<Client?> CallAsync(string email, string password, CancellationToken ct = default)
    {
        var client = await clients.GetByEmailAsync((email ?? "").Trim().ToLowerInvariant(), ct);
        return client != null && hasher.Verify(password ?? "", client.PasswordHash) ? client : null;
    }
}
