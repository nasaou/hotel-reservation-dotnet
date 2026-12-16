using Hotel.Application.Abstractions;
using Hotel.Domain;
using Hotel.Domain.Clients.Ports;

namespace Hotel.Application.Clients;

/// <summary>The back office fixing a client's name or phone number.</summary>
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
