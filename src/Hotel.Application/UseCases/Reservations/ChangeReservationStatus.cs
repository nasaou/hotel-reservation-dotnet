using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Ports.Persistence;

namespace Hotel.Application.UseCases.Reservations;

/// <summary>The back office moving a stay along: confirm, check in, check out, cancel.</summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class ChangeReservationStatus(IReservationRepository reservations, IUnitOfWork uow)
{
    public async Task CallAsync(int reservationId, ReservationStatus next, CancellationToken ct = default)
    {
        var reservation = await reservations.GetAsync(reservationId, ct)
                          ?? throw new InvalidBookingRequest("Unknown reservation.");
        reservation.MoveTo(next);
        await uow.SaveChangesAsync(ct);
    }
}
