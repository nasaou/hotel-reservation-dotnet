using Hotel.Application.Abstractions;
using Hotel.Domain.Clients;
using Hotel.Domain.Clients.Ports;

namespace Hotel.Application.Clients;

/// <summary>Signing in on the website. A wrong email and a wrong password look the same from here.</summary>
public class SignInClient(IClientRepository clients, IPasswordHasher hasher)
{
    public async Task<Client?> CallAsync(string email, string password, CancellationToken ct = default)
    {
        var client = await clients.GetByEmailAsync((email ?? "").Trim().ToLowerInvariant(), ct);
        return client != null && hasher.Verify(password ?? "", client.PasswordHash) ? client : null;
    }
}
