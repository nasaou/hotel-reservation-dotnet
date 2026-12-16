using Hotel.Domain;
using Hotel.Domain.Reservations;
using Hotel.Domain.Reservations.Ports;

namespace Hotel.Application.Reservations;

/// <summary>The back-office reservation list: filter, sort, page.</summary>
public class SearchReservations(IReservationRepository reservations)
{
    public Task<Page<Reservation>> CallAsync(ReservationQuery query, int page = 1, int pageSize = 20,
        CancellationToken ct = default) =>
        reservations.SearchAsync(query, page, Math.Clamp(pageSize, 1, 200), ct);
}
