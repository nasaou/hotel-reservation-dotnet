using Hotel.Domain.Reservations;
using Hotel.Domain.Reservations.Ports;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure;

/// <summary>Read-only payment adapter, used by the dashboard for the revenue figure.</summary>
public class PaymentRepository(HotelDbContext db) : IPaymentRepository
{
    public Task<List<Payment>> ListSinceAsync(DateTime sinceUtc, CancellationToken ct = default) =>
        db.Payments.Where(p => p.PaidAtUtc >= sinceUtc).ToListAsync(ct);
}
