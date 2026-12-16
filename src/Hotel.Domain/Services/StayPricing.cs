using Hotel.Domain.Models.Reservations;

namespace Hotel.Domain.Services;

/// <summary>
/// What a stay costs. A domain service rather than a method on the reservation, because the
/// price depends on the room's rate, which the reservation does not own.
/// </summary>
public static class StayPricing
{
    public static decimal PriceFor(decimal pricePerNight, StayPeriod period)
    {
        if (pricePerNight < 0) throw new InvalidBookingRequest("A nightly rate cannot be negative.");
        return decimal.Round(pricePerNight * period.Nights, 2, MidpointRounding.AwayFromZero);
    }
}
