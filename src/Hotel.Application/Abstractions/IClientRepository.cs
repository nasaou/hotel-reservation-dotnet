using Hotel.Domain;

namespace Hotel.Application.Abstractions;

public interface IClientRepository
{
    Task<Client?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<Client?> GetByIdAsync(int id, CancellationToken ct = default);
    Task AddAsync(Client client, CancellationToken ct = default);
    void Remove(Client client);
    Task<bool> HasReservationsAsync(int clientId, CancellationToken ct = default);
    Task<PagedResult<Client>> SearchAsync(string? text, int page, int pageSize, CancellationToken ct = default);
}
