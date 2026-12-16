using Hotel.Domain.Models.Clients;
using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Models.Staff;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure.Persistence;

public class HotelDbContext : DbContext
{
    public HotelDbContext(DbContextOptions<HotelDbContext> options) : base(options) { }
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>().HasIndex(u => u.Email).IsUnique();
        b.Entity<Client>().HasIndex(c => c.Email).IsUnique();
        b.Entity<Room>().HasIndex(r => r.Number).IsUnique();
        b.Entity<RoomType>().Property(t => t.PricePerNight).HasPrecision(10, 2);

        b.Entity<Reservation>(e =>
        {
            // The code is stored as a plain string in its original column; the domain reads it
            // back through the ReservationCode value object.
            e.Property(r => r.CodeValue).HasColumnName("Code").HasMaxLength(16).IsRequired();
            e.HasIndex(r => r.CodeValue).IsUnique();
            e.Ignore(r => r.Code);

            // The period is a value object too, and keeps the two original columns.
            e.ComplexProperty(r => r.Period, p =>
            {
                p.Property(x => x.CheckIn).HasColumnName("CheckIn");
                p.Property(x => x.CheckOut).HasColumnName("CheckOut");
            });

            e.Property(r => r.Status).HasConversion<string>();
            e.Property(r => r.TotalPrice).HasPrecision(10, 2);
            e.HasMany(r => r.Payments).WithOne().HasForeignKey(p => p.ReservationId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Payment>().Property(p => p.Amount).HasPrecision(10, 2);
    }
}
