namespace Hotel.Domain.Reservations;

/// <summary>
/// A request that cannot even be attempted: bad dates, an amount that is not a payment.
/// It derives from ArgumentException so the screens that already catch that keep working.
/// </summary>
public class InvalidBookingRequest(string message) : ArgumentException(message);

/// <summary>
/// The request is well formed but the rules refuse it: the room is taken, the stay already
/// started, the payment is more than what is left to pay.
/// </summary>
public class ReservationRuleViolation(string message) : InvalidOperationException(message);
