using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain.Ports.Platform;

namespace Hotel.Application.UseCases.Reservations;

/// <summary>
/// "The guest paid." The money is added to the reservation, which owns the balance rule, and
/// saved with it in one transaction.
/// </summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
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
