using Hotel.Domain.Models.Reservations;
using Hotel.Domain;

namespace Hotel.Domain.Ports.Persistence;

/// <summary>
/// The only way in and out of the reservations table. The port speaks the domain's language:
/// a <see cref="StayPeriod"/>, a <see cref="ReservationQuery"/>, a <see cref="Page{T}"/>.
/// The overlap rule itself is <see cref="StayPeriod.Overlaps"/>; the adapter translates it into
/// SQL and a test pins the two together.
/// </summary>
// PORT (outbound): the domain says what it needs; an adapter in Hotel.Infrastructure provides it.
public interface IReservationRepository
{
    Task AddAsync(Reservation reservation, CancellationToken ct = default);

    /// <summary>The reservation with its guest, its room (and room type) and its payments.</summary>
    Task<Reservation?> GetAsync(int id, CancellationToken ct = default);

    Task<List<Reservation>> ListByClientAsync(int clientId, CancellationToken ct = default);

    /// <summary>Ids of the rooms whose non-cancelled stay overlaps <paramref name="period"/>.</summary>
    Task<List<int>> GetBusyRoomIdsAsync(StayPeriod period, CancellationToken ct = default);

    Task<Page<Reservation>> SearchAsync(ReservationQuery query, int page, int pageSize, CancellationToken ct = default);

    Task<List<Reservation>> ListAsync(ReservationQuery query, CancellationToken ct = default);

    /// <summary>Non-cancelled reservations overlapping <paramref name="period"/>.</summary>
    Task<List<Reservation>> ListOverlappingAsync(StayPeriod period, CancellationToken ct = default);
}
