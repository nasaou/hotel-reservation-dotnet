using Hotel.Domain;

namespace Hotel.Application.Abstractions;

public interface IPaymentRepository
{
    Task AddAsync(Payment payment, CancellationToken ct = default);
    Task<List<Payment>> ListSinceAsync(DateTime sinceUtc, CancellationToken ct = default);
}
