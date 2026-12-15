using Hotel.Application.Abstractions;
using Hotel.Domain;

namespace Hotel.Infrastructure;

/// Creates the SQLite file and demo rooms on first run.
internal static class DbSeeder
{
    public static void EnsureCreatedAndSeed(HotelDbContext db, IPasswordHasher hasher)
    {
        db.Database.EnsureCreated();
        if (!db.Users.Any())   // demo admin for the back office: change the password in real use
            db.Users.Add(new AppUser { Email = "admin@hotel.local", FullName = "Administrator", Role = UserRole.Admin, PasswordHash = hasher.Hash("Admin12345") });
        db.SaveChanges();
        if (db.RoomTypes.Any()) return;
        var single = new RoomType { Name = "Single", Description = "Cosy room for one guest, city view.", PricePerNight = 60m, Capacity = 1 };
        var dbl = new RoomType { Name = "Double", Description = "Queen bed, balcony, free breakfast.", PricePerNight = 95m, Capacity = 2 };
        var fam = new RoomType { Name = "Family Suite", Description = "Two bedrooms, living area, up to 4 guests.", PricePerNight = 170m, Capacity = 4 };
        db.RoomTypes.AddRange(single, dbl, fam);
        for (var i = 1; i <= 3; i++) db.Rooms.Add(new Room { Number = $"10{i}", RoomType = single });
        for (var i = 1; i <= 4; i++) db.Rooms.Add(new Room { Number = $"20{i}", RoomType = dbl });
        for (var i = 1; i <= 2; i++) db.Rooms.Add(new Room { Number = $"30{i}", RoomType = fam });
        db.SaveChanges();
    }
}
