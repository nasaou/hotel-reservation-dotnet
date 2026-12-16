using Hotel.Domain.Models.Clients;

namespace Hotel.Domain.Ports.Persistence;

/// <summary>
/// The only way in and out of the clients table.
/// </summary>
// PORT (outbound): the domain says what it needs; an adapter in Hotel.Infrastructure provides it.
public interface IClientRepository
{
    Task<Client?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<Client?> GetByIdAsync(int id, CancellationToken ct = default);
    Task AddAsync(Client client, CancellationToken ct = default);
    void Remove(Client client);

    /// <summary>
    /// A read across aggregates, and it is here on purpose: a client who has reservations cannot
    /// be deleted, because the booking history has to stay readable.
    /// </summary>
    Task<bool> HasReservationsAsync(int clientId, CancellationToken ct = default);

    Task<Page<Client>> SearchAsync(string? text, int page, int pageSize, CancellationToken ct = default);
}
