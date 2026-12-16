using Hotel.Application.Abstractions;
using Hotel.Domain.Reservations;
using Hotel.Domain.Reservations.Ports;

namespace Hotel.Application.Reservations;

/// <summary>
/// "The guest paid." The money is added to the reservation, which owns the balance rule, and
/// saved with it in one transaction.
/// </summary>
public class RecordPayment(IReservationRepository reservations, IUnitOfWork uow, IClock clock)
{
    public async Task<Payment> CallAsync(int reservationId, decimal amount, PaymentMethod method,
        CancellationToken ct = default)
    {
        var reservation = await reservations.GetAsync(reservationId, ct)
                          ?? throw new InvalidBookingRequest("Unknown reservation.");
        var payment = reservation.AddPayment(amount, method, clock.UtcNow);
        await uow.SaveChangesAsync(ct);
        return payment;
    }
}
