using Hotel.Domain.Reservations;
using Hotel.Domain.Reservations.Ports;

namespace Hotel.Application.Reservations;

/// <summary>"My bookings", newest first.</summary>
public class ListReservationsForClient(IReservationRepository reservations)
{
    public Task<List<Reservation>> CallAsync(int clientId, CancellationToken ct = default) =>
        reservations.ListByClientAsync(clientId, ct);
}
