using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain;
using Hotel.Infrastructure.Persistence.Queries;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure.Persistence.Repositories;

/// <summary>
/// The only adapter for the reservations table. Booking, back office and dashboard all read
/// through here. The queries it builds live in <see cref="ReservationQueries"/> so the report
/// adapter runs exactly the same filter and the same overlap window.
/// </summary>
// ADAPTER for IReservationRepository (port in Hotel.Domain.Ports).
public class ReservationRepository(HotelDbContext db) : IReservationRepository
{
    public async Task AddAsync(Reservation reservation, CancellationToken ct = default) =>
        await db.Reservations.AddAsync(reservation, ct);

    public Task<Reservation?> GetAsync(int id, CancellationToken ct = default) =>
        db.Reservations.Include(r => r.Room).ThenInclude(x => x!.RoomType).Include(r => r.Client).Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<List<Reservation>> ListByClientAsync(int clientId, CancellationToken ct = default) =>
        db.Reservations.Include(r => r.Room).ThenInclude(x => x!.RoomType)
            .Where(r => r.ClientId == clientId).OrderByDescending(r => r.CreatedAtUtc).ToListAsync(ct);

    public Task<List<int>> GetBusyRoomIdsAsync(StayPeriod period, CancellationToken ct = default) =>
        ReservationQueries.Overlapping(db.Reservations, period).Select(r => r.RoomId).Distinct().ToListAsync(ct);

    public Task<List<Reservation>> ListOverlappingAsync(StayPeriod period, CancellationToken ct = default) =>
        ReservationQueries.Overlapping(db.Reservations.Include(r => r.Payments).Include(r => r.Room), period).ToListAsync(ct);

    public Task<Page<Reservation>> SearchAsync(ReservationQuery query, int page, int pageSize, CancellationToken ct = default)
        => ReservationQueries.Base(db, query).AsSplitQuery().ToPagedAsync(page, pageSize, ct);

    public Task<List<Reservation>> ListAsync(ReservationQuery query, CancellationToken ct = default)
        => ReservationQueries.Base(db, query).AsSplitQuery().ToListAsync(ct);
}
