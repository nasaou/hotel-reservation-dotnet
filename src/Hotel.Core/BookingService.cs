using Hotel.Core.Data;
using Hotel.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Core.Services;

/// Booking rules shared by the WPF back office and the MVC front office.
public class BookingService
{
    private readonly HotelDbContext _db;
    public BookingService(HotelDbContext db) => _db = db;

    /// Two stays overlap when each starts before the other ends.
    /// CheckOut is exclusive, so back-to-back stays (out 10th, in 10th) do NOT overlap.
    public static bool Overlaps(DateOnly aIn, DateOnly aOut, DateOnly bIn, DateOnly bOut)
        => aIn < bOut && bIn < aOut;

    public async Task<List<Room>> FindAvailableRoomsAsync(
        DateOnly checkIn, DateOnly checkOut, int? roomTypeId = null, int guests = 1)
    {
        if (checkOut <= checkIn) throw new ArgumentException("Check-out must be after check-in.");

        var busyRoomIds = await _db.Reservations
            .Where(r => r.Status != ReservationStatus.Cancelled
                        && r.CheckIn < checkOut && checkIn < r.CheckOut)
            .Select(r => r.RoomId).Distinct().ToListAsync();

        return await _db.Rooms.Include(r => r.RoomType)
            .Where(r => r.IsActive && !busyRoomIds.Contains(r.Id)
                        && (roomTypeId == null || r.RoomTypeId == roomTypeId)
                        && r.RoomType!.Capacity >= guests)
            .OrderBy(r => r.RoomType!.PricePerNight).ThenBy(r => r.Number)
            .ToListAsync();
    }

    public async Task<Reservation> BookAsync(int clientId, int roomId, DateOnly checkIn, DateOnly checkOut)
    {
        if (checkIn < DateOnly.FromDateTime(DateTime.UtcNow.Date))
            throw new ArgumentException("Check-in cannot be in the past.");
        var room = await _db.Rooms.Include(r => r.RoomType).FirstOrDefaultAsync(r => r.Id == roomId)
                   ?? throw new ArgumentException("Unknown room.");
        var free = await FindAvailableRoomsAsync(checkIn, checkOut);
        if (!free.Any(r => r.Id == roomId))
            throw new InvalidOperationException("Room is not available for these dates.");

        var nights = checkOut.DayNumber - checkIn.DayNumber;
        var res = new Reservation
        {
            Code = "HB-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            ClientId = clientId, RoomId = roomId, CheckIn = checkIn, CheckOut = checkOut,
            TotalPrice = nights * room.RoomType!.PricePerNight,
            Status = ReservationStatus.Confirmed
        };
        _db.Reservations.Add(res);
        await _db.SaveChangesAsync();
        return res;
    }

    public async Task CancelAsync(int reservationId)
    {
        var r = await _db.Reservations.FindAsync(reservationId)
                ?? throw new ArgumentException("Unknown reservation.");
        if (r.Status is ReservationStatus.CheckedIn or ReservationStatus.CheckedOut)
            throw new InvalidOperationException("Cannot cancel a stay that has started.");
        r.Status = ReservationStatus.Cancelled;
        await _db.SaveChangesAsync();
    }
}
