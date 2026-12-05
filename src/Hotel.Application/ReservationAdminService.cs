using Hotel.Application.Abstractions;
using Hotel.Domain;

namespace Hotel.Application;

/// Back-office reservation tracking and payments.
public class ReservationAdminService(IReservationQueries queries, IReservationRepository reservations,
    IPaymentRepository payments, IUnitOfWork uow, IClock clock)
{
    public Task<PagedResult<Reservation>> SearchAsync(ReservationFilter filter, int page = 1, int pageSize = 20,
        CancellationToken ct = default) => queries.SearchAsync(filter, page, Math.Clamp(pageSize, 1, 200), ct);

    public static decimal Paid(Reservation r) => r.Payments.Sum(p => p.Amount);
    public static decimal Balance(Reservation r) => r.TotalPrice - Paid(r);

    public async Task<Payment> RecordPaymentAsync(int reservationId, decimal amount, PaymentMethod method,
        CancellationToken ct = default)
    {
        if (amount <= 0) throw new ArgumentException("Amount must be positive.");
        var r = await reservations.GetByIdAsync(reservationId, ct) ?? throw new ArgumentException("Unknown reservation.");
        if (r.Status == ReservationStatus.Cancelled) throw new InvalidOperationException("Reservation is cancelled.");
        if (amount > Balance(r)) throw new InvalidOperationException("Payment exceeds the remaining balance.");
        var p = new Payment { ReservationId = r.Id, Amount = amount, Method = method, PaidAtUtc = clock.UtcNow };
        await payments.AddAsync(p, ct);
        await uow.SaveChangesAsync(ct);
        return p;
    }

    /// Allowed moves: Pending/Confirmed -> CheckedIn -> CheckedOut; anything not started -> Cancelled.
    public async Task ChangeStatusAsync(int reservationId, ReservationStatus next, CancellationToken ct = default)
    {
        var r = await reservations.GetByIdAsync(reservationId, ct) ?? throw new ArgumentException("Unknown reservation.");
        var ok = (r.Status, next) switch
        {
            (ReservationStatus.Pending or ReservationStatus.Confirmed, ReservationStatus.CheckedIn) => true,
            (ReservationStatus.CheckedIn, ReservationStatus.CheckedOut) => true,
            (ReservationStatus.Pending or ReservationStatus.Confirmed, ReservationStatus.Cancelled) => true,
            (ReservationStatus.Pending, ReservationStatus.Confirmed) => true,
            _ => false
        };
        if (!ok) throw new InvalidOperationException($"Cannot move a reservation from {r.Status} to {next}.");
        r.Status = next;
        await uow.SaveChangesAsync(ct);
    }
}
