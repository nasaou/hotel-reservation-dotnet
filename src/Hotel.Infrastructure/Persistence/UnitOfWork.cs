using Hotel.Application.Abstractions;

namespace Hotel.Infrastructure;

public class EfUnitOfWork(HotelDbContext db) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
