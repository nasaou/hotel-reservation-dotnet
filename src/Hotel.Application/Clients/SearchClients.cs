using Hotel.Domain;
using Hotel.Domain.Clients;
using Hotel.Domain.Clients.Ports;

namespace Hotel.Application.Clients;

/// <summary>The back-office client list: filter by text, one page at a time.</summary>
public class SearchClients(IClientRepository clients)
{
    public Task<Page<Client>> CallAsync(string? text, int page = 1, int pageSize = 20, CancellationToken ct = default) =>
        clients.SearchAsync(string.IsNullOrWhiteSpace(text) ? null : text, page, pageSize, ct);
}
