using Hotel.Core.Data;
using Hotel.Core.Models;
using Hotel.Core.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class BookingServiceTests : IDisposable
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:");
    private readonly HotelDbContext _db;
    private readonly BookingService _svc;
    private static DateOnly D(int days) => DateOnly.FromDateTime(DateTime.UtcNow.Date).AddDays(days);

    public BookingServiceTests()
    {
        _conn.Open();
        _db = new HotelDbContext(new DbContextOptionsBuilder<HotelDbContext>().UseSqlite(_conn).Options);
        _db.Database.EnsureCreated();
        var t = new RoomType { Name = "Double", PricePerNight = 100m, Capacity = 2 };
        _db.RoomTypes.Add(t);
        _db.Rooms.Add(new Room { Number = "101", RoomType = t });
        _db.Clients.Add(new Client { Email = "a@b.c", FullName = "A" });
        _db.SaveChanges();
        _svc = new BookingService(_db);
    }

    [Fact] public void Overlap_back_to_back_is_not_overlap() =>
        Assert.False(BookingService.Overlaps(D(1), D(3), D(3), D(5)));

    [Fact] public void Overlap_inside_is_overlap() =>
        Assert.True(BookingService.Overlaps(D(1), D(5), D(2), D(3)));

    [Fact] public async Task Book_computes_total_and_blocks_double_booking()
    {
        var r = await _svc.BookAsync(1, 1, D(2), D(5));
        Assert.Equal(300m, r.TotalPrice);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _svc.BookAsync(1, 1, D(4), D(6)));
    }

    [Fact] public async Task Back_to_back_stays_are_allowed()
    {
        await _svc.BookAsync(1, 1, D(2), D(5));
        var r2 = await _svc.BookAsync(1, 1, D(5), D(7));
        Assert.Equal(200m, r2.TotalPrice);
    }

    [Fact] public async Task Cancel_frees_the_room()
    {
        var r = await _svc.BookAsync(1, 1, D(2), D(5));
        await _svc.CancelAsync(r.Id);
        Assert.Single(await _svc.FindAvailableRoomsAsync(D(2), D(5)));
    }

    [Fact] public async Task Capacity_and_dates_are_validated()
    {
        Assert.Empty(await _svc.FindAvailableRoomsAsync(D(2), D(5), guests: 3));
        await Assert.ThrowsAsync<ArgumentException>(() => _svc.FindAvailableRoomsAsync(D(5), D(2)));
        await Assert.ThrowsAsync<ArgumentException>(() => _svc.BookAsync(1, 1, D(-1), D(1)));
    }

    public void Dispose() { _db.Dispose(); _conn.Dispose(); }
}
