using Hotel.Domain.Ports.Persistence;

namespace Hotel.Infrastructure.Persistence;

// ADAPTER for IUnitOfWork (port in Hotel.Domain.Ports).
public class EfUnitOfWork(HotelDbContext db) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
