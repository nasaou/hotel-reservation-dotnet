using Hotel.Domain;

namespace Hotel.Application.Abstractions;

public interface IUserRepository
{
    Task<AppUser?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<AppUser?> GetByIdAsync(int id, CancellationToken ct = default);
    Task AddAsync(AppUser user, CancellationToken ct = default);
    void Remove(AppUser user);
    Task<PagedResult<AppUser>> SearchAsync(string? text, int page, int pageSize, CancellationToken ct = default);
}

public interface IClientQueries
{
    Task<bool> HasReservationsAsync(int clientId, CancellationToken ct = default);
    Task<PagedResult<Client>> SearchAsync(string? text, int page, int pageSize, CancellationToken ct = default);
}

public interface IRoomTypeRepository
{
    Task<List<RoomType>> ListAsync(CancellationToken ct = default);
    Task<RoomType?> GetByIdAsync(int id, CancellationToken ct = default);
    Task AddAsync(RoomType type, CancellationToken ct = default);
    Task<RoomType?> GetByNameAsync(string name, CancellationToken ct = default);
}

public interface IRoomCatalog
{
    Task<List<Room>> ListAllAsync(CancellationToken ct = default);
    Task AddAsync(Room room, CancellationToken ct = default);
    Task<Room?> GetByNumberAsync(string number, CancellationToken ct = default);
}

public interface IReservationQueries
{
    Task<PagedResult<Reservation>> SearchAsync(ReservationFilter filter, int page, int pageSize, CancellationToken ct = default);
    Task<List<Reservation>> ListAsync(ReservationFilter filter, CancellationToken ct = default);
    /// Reservations that are not cancelled and overlap [from, to).
    Task<List<Reservation>> ListActiveOverlappingAsync(DateOnly from, DateOnly to, CancellationToken ct = default);
}

public interface IPaymentRepository
{
    Task AddAsync(Payment payment, CancellationToken ct = default);
    Task<List<Payment>> ListSinceAsync(DateTime sinceUtc, CancellationToken ct = default);
}

public interface IReservationExcelExporter { byte[] Export(IEnumerable<Reservation> reservations); }
