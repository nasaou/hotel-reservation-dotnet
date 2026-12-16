using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Ports.Persistence;

namespace Hotel.Application.UseCases.Reservations;

/// <summary>"My bookings", newest first.</summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class ListReservationsForClient(IReservationRepository reservations)
{
    public Task<List<Reservation>> CallAsync(int clientId, CancellationToken ct = default) =>
        reservations.ListByClientAsync(clientId, ct);
}
