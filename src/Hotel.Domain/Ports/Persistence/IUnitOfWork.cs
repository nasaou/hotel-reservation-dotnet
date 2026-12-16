namespace Hotel.Domain.Ports.Persistence;

// PORT (outbound): the domain says what it needs; an adapter in Hotel.Infrastructure provides it.
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct = default);
}
