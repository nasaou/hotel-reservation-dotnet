using Hotel.Application;
using Hotel.Application.Abstractions;
using Hotel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure;

public class ClientRepository(HotelDbContext db) : IClientRepository
{
    public Task<Client?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        db.Clients.FirstOrDefaultAsync(c => c.Email == email, ct);

    public Task<Client?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Clients.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task AddAsync(Client client, CancellationToken ct = default) =>
        await db.Clients.AddAsync(client, ct);

    public void Remove(Client client) => db.Clients.Remove(client);

    public Task<bool> HasReservationsAsync(int clientId, CancellationToken ct = default) =>
        db.Reservations.AnyAsync(r => r.ClientId == clientId, ct);

    public Task<PagedResult<Client>> SearchAsync(string? text, int page, int pageSize, CancellationToken ct = default)
    {
        var q = db.Clients.AsQueryable();
        if (!string.IsNullOrWhiteSpace(text))
        {
            var t = text.Trim().ToLower();
            q = q.Where(c => c.Email.ToLower().Contains(t) || c.FullName.ToLower().Contains(t) || c.Phone.Contains(t));
        }
        return q.OrderBy(c => c.FullName).ToPagedAsync(page, pageSize, ct);
    }
}
