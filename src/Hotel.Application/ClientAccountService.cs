using Hotel.Application.Abstractions;
using Hotel.Domain;

namespace Hotel.Application;

/// Account creation and sign-in for front-office clients.
public class ClientAccountService
{
    private readonly IClientRepository _clients;
    private readonly IPasswordHasher _hasher;
    private readonly IUnitOfWork _uow;

    public ClientAccountService(IClientRepository clients, IPasswordHasher hasher, IUnitOfWork uow)
    { _clients = clients; _hasher = hasher; _uow = uow; }

    public async Task<Client> RegisterAsync(string email, string fullName, string phone, string password,
        CancellationToken ct = default)
    {
        email = email.Trim().ToLowerInvariant();
        if (!email.Contains('@')) throw new ArgumentException("Invalid email.");
        if (string.IsNullOrWhiteSpace(fullName)) throw new ArgumentException("Full name is required.");
        if (password.Length < 8) throw new ArgumentException("Password must have at least 8 characters.");
        if (await _clients.GetByEmailAsync(email, ct) != null)
            throw new InvalidOperationException("An account with this email already exists.");
        var c = new Client { Email = email, FullName = fullName.Trim(), Phone = phone.Trim(),
                             PasswordHash = _hasher.Hash(password) };
        await _clients.AddAsync(c, ct);
        await _uow.SaveChangesAsync(ct);
        return c;
    }

    public async Task<Client?> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        var c = await _clients.GetByEmailAsync(email.Trim().ToLowerInvariant(), ct);
        return c != null && _hasher.Verify(password, c.PasswordHash) ? c : null;
    }
}
