namespace Hotel.Domain.Models.Reservations;

public enum ReservationStatus { Pending, Confirmed, CheckedIn, CheckedOut, Cancelled }

public enum PaymentMethod { Cash, Card, Transfer }

/// <summary>
/// The only legal moves for a reservation. A stay moves forward and never back, and a stay that
/// has started cannot be cancelled.
/// </summary>
public static class ReservationLifecycle
{
    public static bool CanMove(ReservationStatus from, ReservationStatus to) => (from, to) switch
    {
        (ReservationStatus.Pending, ReservationStatus.Confirmed) => true,
        (ReservationStatus.Pending or ReservationStatus.Confirmed, ReservationStatus.CheckedIn) => true,
        (ReservationStatus.CheckedIn, ReservationStatus.CheckedOut) => true,
        (ReservationStatus.Pending or ReservationStatus.Confirmed, ReservationStatus.Cancelled) => true,
        _ => false
    };

    /// <summary>Everything still ahead of this status, used to name what was allowed in an error.</summary>
    public static IReadOnlyList<ReservationStatus> Next(ReservationStatus from) =>
        Enum.GetValues<ReservationStatus>().Where(to => CanMove(from, to)).ToArray();
}
