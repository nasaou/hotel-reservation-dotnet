using Hotel.Domain.Models.Clients;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain;

namespace Hotel.Application.UseCases.Clients;

/// <summary>The back-office client list: filter by text, one page at a time.</summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class SearchClients(IClientRepository clients)
{
    public Task<Page<Client>> CallAsync(string? text, int page = 1, int pageSize = 20, CancellationToken ct = default) =>
        clients.SearchAsync(string.IsNullOrWhiteSpace(text) ? null : text, page, pageSize, ct);
}
