using Hotel.Application.Abstractions;
using Hotel.Domain;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure;

public class PaymentRepository(HotelDbContext db) : IPaymentRepository
{
    public async Task AddAsync(Payment payment, CancellationToken ct = default) =>
        await db.Payments.AddAsync(payment, ct);

    // SQLite cannot compare decimals/dates in SQL reliably, so filter after loading (payments are few).
    public async Task<List<Payment>> ListSinceAsync(DateTime sinceUtc, CancellationToken ct = default) =>
        (await db.Payments.ToListAsync(ct)).Where(p => p.PaidAtUtc >= sinceUtc).ToList();
}
