namespace Hotel.Domain.Models.Reservations;

/// <summary>
/// A stay: the two dates that bound it, the number of nights, and the one place the overlap
/// rule is written. Check-out is exclusive, so a stay ending on the 5th leaves the room free
/// for a stay starting on the 5th.
/// </summary>
public sealed class StayPeriod
{
    private StayPeriod() { }                       // EF Core

    private StayPeriod(DateOnly checkIn, DateOnly checkOut)
    {
        CheckIn = checkIn;
        CheckOut = checkOut;
    }

    public DateOnly CheckIn { get; private set; }
    public DateOnly CheckOut { get; private set; }
    public int Nights => CheckOut.DayNumber - CheckIn.DayNumber;

    /// <summary>A period that is allowed to exist. Anything else is refused here, not later.</summary>
    public static StayPeriod Create(DateOnly checkIn, DateOnly checkOut)
    {
        if (checkOut <= checkIn)
            throw new InvalidBookingRequest($"Check-out ({checkOut:yyyy-MM-dd}) must be after check-in ({checkIn:yyyy-MM-dd}).");
        return new StayPeriod(checkIn, checkOut);
    }

    /// <summary>Rows read back from the store are not re-validated: they only got in through Create.</summary>
    internal static StayPeriod FromStorage(DateOnly checkIn, DateOnly checkOut) => new(checkIn, checkOut);

    /// <summary>Two stays collide when each starts before the other ends. Back-to-back does not collide.</summary>
    public bool Overlaps(StayPeriod other) => CheckIn < other.CheckOut && other.CheckIn < CheckOut;

    public bool StartsBefore(DateOnly date) => CheckIn < date;
    public bool EndsAfter(DateOnly date) => CheckOut > date;

    public override string ToString() => $"{CheckIn:yyyy-MM-dd} to {CheckOut:yyyy-MM-dd} ({Nights} nights)";
}
