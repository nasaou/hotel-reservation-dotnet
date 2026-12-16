using Hotel.Application.Abstractions;
using Hotel.Domain;
using Hotel.Domain.Clients.Ports;

namespace Hotel.Application.Clients;

/// <summary>A client with bookings cannot be deleted: the reservation history has to stay readable.</summary>
public class DeleteClient(IClientRepository clients, IUnitOfWork uow)
{
    public async Task CallAsync(int clientId, CancellationToken ct = default)
    {
        var client = await clients.GetByIdAsync(clientId, ct)
                     ?? throw new InvalidRequest("Unknown client.");
        if (await clients.HasReservationsAsync(clientId, ct))
            throw new RuleViolation("This client has reservations and cannot be deleted.");
        clients.Remove(client);
        await uow.SaveChangesAsync(ct);
    }
}
