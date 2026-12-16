using Hotel.Application.Abstractions;
using Hotel.Domain.Reservations;
using Hotel.Domain.Reservations.Ports;

namespace Hotel.Application.Reservations;

/// <summary>The back office moving a stay along: confirm, check in, check out, cancel.</summary>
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
