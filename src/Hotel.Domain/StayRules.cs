namespace Hotel.Domain;

/// Pure business rules with no dependencies (easy to unit test).
public static class StayRules
{
    /// CheckOut is exclusive, so back-to-back stays do not overlap.
    public static bool Overlaps(DateOnly aIn, DateOnly aOut, DateOnly bIn, DateOnly bOut)
        => aIn < bOut && bIn < aOut;

    public static decimal Price(decimal perNight, DateOnly checkIn, DateOnly checkOut)
        => perNight * (checkOut.DayNumber - checkIn.DayNumber);
}
