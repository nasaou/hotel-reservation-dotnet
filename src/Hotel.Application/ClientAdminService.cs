using Hotel.Application.Abstractions;
using Hotel.Domain;

namespace Hotel.Application;

/// Back-office CRUD for customers. A client who has reservations cannot be deleted (history must stay).
public class ClientAdminService(IClientRepository clients, IClientQueries queries, IPasswordHasher hasher, IUnitOfWork uow)
{
    public Task<PagedResult<Client>> SearchAsync(string? text, int page = 1, int pageSize = 20, CancellationToken ct = default)
        => queries.SearchAsync(text, page, pageSize, ct);

    public async Task<Client> CreateAsync(string email, string fullName, string phone, CancellationToken ct = default)
    {
        email = email.Trim().ToLowerInvariant();
        if (!email.Contains('@')) throw new ArgumentException("Invalid email.");
        if (string.IsNullOrWhiteSpace(fullName)) throw new ArgumentException("Name is required.");
        if (await clients.GetByEmailAsync(email, ct) != null) throw new InvalidOperationException("A client with this email already exists.");
        // Created by staff: no usable password until the client uses "forgot password"/registers; random hash blocks logins.
        var c = new Client { Email = email, FullName = fullName.Trim(), Phone = phone.Trim(), PasswordHash = hasher.Hash(Guid.NewGuid().ToString("N")) };
        await clients.AddAsync(c, ct); await uow.SaveChangesAsync(ct); return c;
    }

    public async Task UpdateAsync(int id, string fullName, string phone, CancellationToken ct = default)
    {
        var c = await clients.GetByIdAsync(id, ct) ?? throw new ArgumentException("Unknown client.");
        if (string.IsNullOrWhiteSpace(fullName)) throw new ArgumentException("Name is required.");
        c.FullName = fullName.Trim(); c.Phone = phone.Trim(); await uow.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var c = await clients.GetByIdAsync(id, ct) ?? throw new ArgumentException("Unknown client.");
        if (await queries.HasReservationsAsync(id, ct)) throw new InvalidOperationException("This client has reservations and cannot be deleted.");
        clients.Remove(c); await uow.SaveChangesAsync(ct);
    }
}
