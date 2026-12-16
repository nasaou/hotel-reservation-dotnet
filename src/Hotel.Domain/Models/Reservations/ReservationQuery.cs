namespace Hotel.Domain.Models.Reservations;

/// <summary>
/// What a back-office screen asks for: a text filter, a status, a date window, a sort.
/// It is part of the reservation language, so the repository port can speak it.
/// </summary>
public record ReservationQuery(
    string? Text = null,
    ReservationStatus? Status = null,
    DateOnly? From = null,
    DateOnly? To = null,
    string SortBy = "checkin",
    bool Descending = false);
