namespace Hotel.Domain.Reservations.Ports;

/// <summary>
/// Payments are written through the reservation they belong to; this port only reads them,
/// for the dashboard's revenue figure.
/// </summary>
public interface IPaymentRepository
{
    Task<List<Payment>> ListSinceAsync(DateTime sinceUtc, CancellationToken ct = default);
}
