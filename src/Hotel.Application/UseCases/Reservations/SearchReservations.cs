using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain;

namespace Hotel.Application.UseCases.Reservations;

/// <summary>The back-office reservation list: filter, sort, page.</summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class SearchReservations(IReservationRepository reservations)
{
    public Task<Page<Reservation>> CallAsync(ReservationQuery query, int page = 1, int pageSize = 20,
        CancellationToken ct = default) =>
        reservations.SearchAsync(query, page, Math.Clamp(pageSize, 1, 200), ct);
}
