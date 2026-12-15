using Hotel.Domain;

namespace Hotel.Application.Abstractions;

/// One port per aggregate. The overlap queries here are the runtime expression of
/// StayRules.Overlaps; a test keeps the two in step.
public interface IReservationRepository
{
    Task AddAsync(Reservation reservation, CancellationToken ct = default);
    Task<Reservation?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<List<Reservation>> ListByClientAsync(int clientId, CancellationToken ct = default);

    /// Ids of rooms whose non-cancelled stay overlaps [checkIn, checkOut).
    Task<List<int>> GetBusyRoomIdsAsync(DateOnly checkIn, DateOnly checkOut, CancellationToken ct = default);

    Task<PagedResult<Reservation>> SearchAsync(ReservationFilter filter, int page, int pageSize, CancellationToken ct = default);
    Task<List<Reservation>> ListAsync(ReservationFilter filter, CancellationToken ct = default);

    /// Non-cancelled reservations overlapping [from, to).
    Task<List<Reservation>> ListActiveOverlappingAsync(DateOnly from, DateOnly to, CancellationToken ct = default);
}
