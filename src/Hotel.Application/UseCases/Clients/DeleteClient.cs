using Hotel.Domain.Ports.Persistence;
using Hotel.Domain;

namespace Hotel.Application.UseCases.Clients;

/// <summary>A client with bookings cannot be deleted: the reservation history has to stay readable.</summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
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
