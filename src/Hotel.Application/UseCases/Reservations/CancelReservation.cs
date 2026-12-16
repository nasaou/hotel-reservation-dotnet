using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Ports.Persistence;

namespace Hotel.Application.UseCases.Reservations;

/// <summary>"I changed my mind." Refused by the domain once the stay has started.</summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class CancelReservation(IReservationRepository reservations, IUnitOfWork uow)
{
    public async Task CallAsync(int reservationId, CancellationToken ct = default)
    {
        var reservation = await reservations.GetAsync(reservationId, ct)
                          ?? throw new InvalidBookingRequest("Unknown reservation.");
        reservation.Cancel();
        await uow.SaveChangesAsync(ct);
    }
}
