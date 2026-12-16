using Hotel.Domain.Ports.Persistence;
using Hotel.Domain;

namespace Hotel.Application.UseCases.Clients;

/// <summary>The back office fixing a client's name or phone number.</summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class UpdateClient(IClientRepository clients, IUnitOfWork uow)
{
    public async Task CallAsync(int clientId, string fullName, string phone, CancellationToken ct = default)
    {
        var client = await clients.GetByIdAsync(clientId, ct)
                     ?? throw new InvalidRequest("Unknown client.");
        client.UpdateContact(fullName, phone);
        await uow.SaveChangesAsync(ct);
    }
}
