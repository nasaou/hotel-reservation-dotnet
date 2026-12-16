using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Models.Staff;
using Hotel.Domain.Ports.Platform;

namespace Hotel.Infrastructure.Persistence;

/// Creates the SQLite file and demo rooms on first run.
internal static class DbSeeder
{
    public static void EnsureCreatedAndSeed(HotelDbContext db, IPasswordHasher hasher)
    {
        db.Database.EnsureCreated();

        if (!db.Users.Any())   // demo admin for the back office: change the password in real use
            db.Users.Add(AppUser.Create("admin@hotel.local", "Administrator", hasher.Hash("Admin12345"), UserRole.Admin));
        db.SaveChanges();

        if (db.RoomTypes.Any()) return;

        var single = RoomType.Create("Single", "Cosy room for one guest, city view.", 60m, 1);
        var dbl = RoomType.Create("Double", "Queen bed, balcony, free breakfast.", 95m, 2);
        var family = RoomType.Create("Family Suite", "Two bedrooms, living area, up to 4 guests.", 170m, 4);
        db.RoomTypes.AddRange(single, dbl, family);
        db.SaveChanges();       // the rooms need the type ids

        for (var i = 1; i <= 3; i++) db.Rooms.Add(Room.Create($"10{i}", single.Id));
        for (var i = 1; i <= 4; i++) db.Rooms.Add(Room.Create($"20{i}", dbl.Id));
        for (var i = 1; i <= 2; i++) db.Rooms.Add(Room.Create($"30{i}", family.Id));
        db.SaveChanges();
    }
}
