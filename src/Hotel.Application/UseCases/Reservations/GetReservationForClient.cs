using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Ports.Persistence;

namespace Hotel.Application.UseCases.Reservations;

/// <summary>
/// The customer's own view of a booking. Returns nothing when the reservation belongs to
/// somebody else, so a wrong id cannot be used to peek at another guest's stay.
/// </summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class GetReservationForClient(IReservationRepository reservations)
{
    public async Task<Reservation?> CallAsync(int reservationId, int clientId, CancellationToken ct = default)
    {
        var reservation = await reservations.GetAsync(reservationId, ct);
        return reservation != null && reservation.ClientId == clientId ? reservation : null;
    }
}
