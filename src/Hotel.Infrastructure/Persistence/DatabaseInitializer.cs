using Hotel.Domain.Ports.Persistence;
using Hotel.Domain.Ports.Platform;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Infrastructure.Persistence;

/// The seeding the two screens used to do themselves, behind a port so they never touch a
/// DbContext. Registered as a singleton; it opens its own scope.
// ADAPTER for IDatabaseInitializer (port in Hotel.Domain.Ports).
public class DatabaseInitializer(IServiceProvider services) : IDatabaseInitializer
{
    public void Initialize()
    {
        using var scope = services.CreateScope();
        DbSeeder.EnsureCreatedAndSeed(scope.ServiceProvider.GetRequiredService<HotelDbContext>(),
            scope.ServiceProvider.GetRequiredService<IPasswordHasher>());
    }
}
