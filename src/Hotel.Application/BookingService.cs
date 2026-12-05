using Hotel.Application.Abstractions;
using Hotel.Domain;

namespace Hotel.Application;

/// Use cases for rooms and reservations. Depends only on abstractions.
public class BookingService
{
    private readonly IRoomRepository _rooms;
    private readonly IReservationRepository _reservations;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly IEmailSender _email;
    private readonly IClientRepository _clients;
    private readonly IVoucherGenerator _voucher;

    public BookingService(IRoomRepository rooms, IReservationRepository reservations,
        IClientRepository clients, IUnitOfWork uow, IClock clock, IEmailSender email,
        IVoucherGenerator voucher)
    {
        _rooms = rooms; _reservations = reservations; _clients = clients;
        _uow = uow; _clock = clock; _email = email; _voucher = voucher;
    }

    public async Task<List<Room>> FindAvailableRoomsAsync(DateOnly checkIn, DateOnly checkOut,
        int? roomTypeId = null, int guests = 1, CancellationToken ct = default)
    {
        if (checkOut <= checkIn) throw new ArgumentException("Check-out must be after check-in.");
        var busy = await _reservations.GetBusyRoomIdsAsync(checkIn, checkOut, ct);
        return await _rooms.SearchActiveAsync(roomTypeId, guests, busy, ct);
    }

    public async Task<Reservation> BookAsync(int clientId, int roomId, DateOnly checkIn,
        DateOnly checkOut, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(_clock.UtcNow);
        if (checkIn < today) throw new ArgumentException("Check-in cannot be in the past.");

        var client = await _clients.GetByIdAsync(clientId, ct)
                     ?? throw new ArgumentException("Unknown client.");
        var room = await _rooms.GetByIdAsync(roomId, ct) ?? throw new ArgumentException("Unknown room.");
        var free = await FindAvailableRoomsAsync(checkIn, checkOut, ct: ct);
        if (!free.Any(r => r.Id == roomId))
            throw new InvalidOperationException("Room is not available for these dates.");

        var reservation = new Reservation
        {
            Code = "HB-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            ClientId = clientId, RoomId = roomId, CheckIn = checkIn, CheckOut = checkOut,
            TotalPrice = StayRules.Price(room.RoomType!.PricePerNight, checkIn, checkOut),
            Status = ReservationStatus.Confirmed, CreatedAtUtc = _clock.UtcNow
        };
        await _reservations.AddAsync(reservation, ct);
        await _uow.SaveChangesAsync(ct);

        reservation.Client = client; reservation.Room = room;
        var nights = checkOut.DayNumber - checkIn.DayNumber;
        var body = $"Hello {client.FullName},\n\nYour booking is confirmed.\n\n" +
                   $"Reservation code: {reservation.Code}\n" +
                   $"Room: {room.Number} ({room.RoomType!.Name})\n" +
                   $"Check-in: {checkIn:yyyy-MM-dd}\nCheck-out: {checkOut:yyyy-MM-dd}\n" +
                   $"Nights: {nights}\nTotal: {reservation.TotalPrice:0.00}\n\n" +
                   "Your PDF voucher is attached. Show its QR code at reception.\n\nHotel Atlas";
        var voucher = new EmailAttachment($"voucher-{reservation.Code}.pdf", _voucher.GeneratePdf(reservation), "application/pdf");
        await _email.SendAsync(client.Email, $"Booking confirmed {reservation.Code}", body, ct, new[] { voucher });
        return reservation;
    }

    public async Task CancelAsync(int reservationId, CancellationToken ct = default)
    {
        var r = await _reservations.GetByIdAsync(reservationId, ct)
                ?? throw new ArgumentException("Unknown reservation.");
        if (r.Status is ReservationStatus.CheckedIn or ReservationStatus.CheckedOut)
            throw new InvalidOperationException("Cannot cancel a stay that has started.");
        r.Status = ReservationStatus.Cancelled;
        await _uow.SaveChangesAsync(ct);
    }

    /// Returns the reservation only if it belongs to this client (no peeking at other people's bookings).
    public async Task<Reservation?> GetForClientAsync(int reservationId, int clientId, CancellationToken ct = default)
    {
        var r = await _reservations.GetByIdAsync(reservationId, ct);
        return r != null && r.ClientId == clientId ? r : null;
    }

    public Task<List<Reservation>> ListForClientAsync(int clientId, CancellationToken ct = default)
        => _reservations.ListByClientAsync(clientId, ct);

    /// PDF voucher, only for the booking's owner.
    public async Task<byte[]?> GetVoucherPdfAsync(int reservationId, int clientId, CancellationToken ct = default)
    {
        var r = await GetForClientAsync(reservationId, clientId, ct);
        return r == null ? null : _voucher.GeneratePdf(r);
    }
}
