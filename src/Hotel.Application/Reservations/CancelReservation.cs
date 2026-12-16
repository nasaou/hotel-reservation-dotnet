using Hotel.Application.Abstractions;
using Hotel.Domain.Reservations;
using Hotel.Domain.Reservations.Ports;

namespace Hotel.Application.Reservations;

/// <summary>"I changed my mind." Refused by the domain once the stay has started.</summary>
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
