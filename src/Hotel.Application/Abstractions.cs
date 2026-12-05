using Hotel.Domain;

namespace Hotel.Application.Abstractions;

// Small, focused interfaces (Interface Segregation). Infrastructure implements them
// (Dependency Inversion): the application layer never references EF Core or the file system.

public interface IRoomRepository
{
    Task<Room?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<List<Room>> SearchActiveAsync(int? roomTypeId, int minCapacity,
        IReadOnlyCollection<int> excludeRoomIds, CancellationToken ct = default);
}

public interface IReservationRepository
{
    Task AddAsync(Reservation reservation, CancellationToken ct = default);
    Task<Reservation?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<List<int>> GetBusyRoomIdsAsync(DateOnly checkIn, DateOnly checkOut, CancellationToken ct = default);
    Task<List<Reservation>> ListByClientAsync(int clientId, CancellationToken ct = default);
}

public interface IClientRepository
{
    Task<Client?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<Client?> GetByIdAsync(int id, CancellationToken ct = default);
    Task AddAsync(Client client, CancellationToken ct = default);
    void Remove(Client client);
}

public interface IUnitOfWork { Task SaveChangesAsync(CancellationToken ct = default); }

public interface IClock { DateTime UtcNow { get; } }

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

/// A file sent along with an email (for example the PDF voucher).
public record EmailAttachment(string FileName, byte[] Content, string ContentType);

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default,
        IReadOnlyList<EmailAttachment>? attachments = null);
}
