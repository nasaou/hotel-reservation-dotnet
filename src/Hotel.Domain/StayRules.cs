namespace Hotel.Domain;

/// <summary>
/// Pure business rules for hotel stays, kept free of database or UI dependencies.
/// </summary>
public static class StayRules
{

    public static bool Overlaps(
        DateOnly firstCheckIn,
        DateOnly firstCheckOut,
        DateOnly secondCheckIn,
        DateOnly secondCheckOut)
    {
        bool firstStartsBeforeSecondEnds = firstCheckIn < secondCheckOut;
        bool secondStartsBeforeFirstEnds = secondCheckIn < firstCheckOut;

        return firstStartsBeforeSecondEnds && secondStartsBeforeFirstEnds;
    }


    public static decimal Price(decimal pricePerNight, DateOnly checkIn, DateOnly checkOut)
    {
        int nights = checkOut.DayNumber - checkIn.DayNumber;
        return pricePerNight * nights;
    }
}
