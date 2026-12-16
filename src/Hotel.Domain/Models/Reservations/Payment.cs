namespace Hotel.Domain.Models.Reservations;

/// <summary>
/// Money received for a stay. It is created by <see cref="Reservation.AddPayment"/> and by
/// nothing else, which is why the constructor is not public.
/// </summary>
public sealed class Payment
{
    private Payment() { }                           // EF Core

    internal Payment(decimal amount, PaymentMethod method, DateTime paidAtUtc)
    {
        Amount = amount;
        Method = method;
        PaidAtUtc = paidAtUtc;
    }

    public int Id { get; private set; }
    public int ReservationId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentMethod Method { get; private set; }
    public DateTime PaidAtUtc { get; private set; }
}
