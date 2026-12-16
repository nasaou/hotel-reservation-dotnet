using Hotel.Domain.Models.Clients;
using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Services;
using Hotel.Domain;

namespace Hotel.Domain.Models.Reservations;

/// <summary>
/// The reservation aggregate root. Everything that can change a reservation goes through a
/// method here, so the rules cannot be skipped by a caller that sets a property directly.
/// </summary>
public sealed class Reservation
{
    private readonly List<Payment> _payments = new();

    private Reservation() { }                       // EF Core

    private Reservation(ReservationCode code, int clientId, int roomId, StayPeriod period,
        decimal totalPrice, ReservationStatus status, DateTime createdAtUtc)
    {
        CodeValue = code.Value;
        ClientId = clientId;
        RoomId = roomId;
        Period = period;
        TotalPrice = totalPrice;
        Status = status;
        CreatedAtUtc = createdAtUtc;
    }

    public int Id { get; private set; }

    /// <summary>
    /// The code as it is stored. It stays a string so the back office can search a partial
    /// code in SQL; <see cref="Code"/> is the domain's view of the same value.
    /// </summary>
    public string CodeValue { get; private set; } = "";

    public ReservationCode Code => ReservationCode.From(CodeValue);
    public int ClientId { get; private set; }
    public Client? Client { get; private set; }
    public int RoomId { get; private set; }
    public Room? Room { get; private set; }
    public StayPeriod Period { get; private set; } = null!;
    public decimal TotalPrice { get; private set; }
    public ReservationStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public IReadOnlyList<Payment> Payments => _payments;

    public DateOnly CheckIn => Period.CheckIn;
    public DateOnly CheckOut => Period.CheckOut;
    public int Nights => Period.Nights;
    public decimal AmountPaid => _payments.Sum(p => p.Amount);
    public decimal Balance => TotalPrice - AmountPaid;

    /// <summary>A new reservation starts pending and priced from the room's nightly rate.</summary>
    public static Reservation Book(int clientId, int roomId, StayPeriod period, decimal nightlyRate, DateTime nowUtc)
    {
        if (clientId <= 0) throw new InvalidBookingRequest("A booking needs a client.");
        if (roomId <= 0) throw new InvalidBookingRequest("A booking needs a room.");
        return new Reservation(ReservationCode.New(), clientId, roomId, period,
            StayPricing.PriceFor(nightlyRate, period), ReservationStatus.Pending, nowUtc);
    }

    /// <summary>Moves the stay along, if the lifecycle allows that move.</summary>
    public void MoveTo(ReservationStatus next)
    {
        if (next == Status) return;
        if (!ReservationLifecycle.CanMove(Status, next))
            throw new ReservationRuleViolation($"Cannot move a reservation from {Status} to {next}.");
        Status = next;
    }

    public void Confirm() => MoveTo(ReservationStatus.Confirmed);
    public void MarkCheckedIn() => MoveTo(ReservationStatus.CheckedIn);
    public void MarkCheckedOut() => MoveTo(ReservationStatus.CheckedOut);
    public void Cancel() => MoveTo(ReservationStatus.Cancelled);

    /// <summary>Records money received against this stay, never more than what is left to pay.</summary>
    public Payment AddPayment(decimal amount, PaymentMethod method, DateTime nowUtc)
    {
        if (amount <= 0) throw new InvalidBookingRequest("Amount must be positive.");
        if (Status == ReservationStatus.Cancelled) throw new ReservationRuleViolation("Reservation is cancelled.");
        if (amount > Balance)
            throw new ReservationRuleViolation($"Payment exceeds the remaining balance of {Balance:0.00}.");
        var payment = new Payment(amount, method, nowUtc);
        _payments.Add(payment);
        return payment;
    }

    public override string ToString() => $"{Code} {Period} {Status}";
}
