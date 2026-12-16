using Hotel.Application.Abstractions;
using Hotel.Domain.Clients;
using Hotel.Domain.Clients.Ports;
using Hotel.Domain.Inventory;
using Hotel.Domain.Inventory.Ports;
using Hotel.Domain.Reservations;
using Hotel.Domain.Reservations.Ports;

namespace Hotel.Application.Reservations;

/// <summary>
/// "Book this room for these dates." One use case, in order: the client exists, the room exists
/// and is free, the reservation is created by the domain, saved once, and the guest is told.
/// </summary>
public class BookRoom(
    IReservationRepository reservations,
    IRoomRepository rooms,
    IClientRepository clients,
    IUnitOfWork uow,
    IClock clock,
    IEmailSender email,
    IVoucherGenerator voucher)
{
    public async Task<Reservation> CallAsync(int clientId, int roomId, StayPeriod period, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(clock.UtcNow);
        if (period.CheckIn < today)
            throw new InvalidBookingRequest("Check-in cannot be in the past.");

        var client = await clients.GetByIdAsync(clientId, ct)
                     ?? throw new InvalidBookingRequest("Unknown client.");
        var room = await rooms.GetByIdAsync(roomId, ct)
                   ?? throw new InvalidBookingRequest("Unknown room.");

        var busy = await reservations.GetBusyRoomIdsAsync(period, ct);
        if (busy.Contains(roomId))
            throw new ReservationRuleViolation("Room is not available for these dates.");

        var reservation = Reservation.Book(clientId, roomId, period, room.RoomType!.PricePerNight, clock.UtcNow);
        reservation.Confirm();
        await reservations.AddAsync(reservation, ct);
        await uow.SaveChangesAsync(ct);

        await SendConfirmationAsync(reservation, client, room, ct);
        return reservation;
    }

    private async Task SendConfirmationAsync(Reservation reservation, Client client, Room room, CancellationToken ct)
    {
        var body = $"Hello {client.FullName},\n\nYour booking is confirmed.\n\n" +
                   $"Reservation code: {reservation.Code}\n" +
                   $"Room: {room.Number} ({room.RoomType!.Name})\n" +
                   $"Check-in: {reservation.CheckIn:yyyy-MM-dd}\nCheck-out: {reservation.CheckOut:yyyy-MM-dd}\n" +
                   $"Nights: {reservation.Nights}\nTotal: {reservation.TotalPrice:0.00}\n\n" +
                   "Your PDF voucher is attached. Show its QR code at reception.\n\nHotel Atlas";

        var attachment = new EmailAttachment(
            $"voucher-{reservation.Code}.pdf",
            voucher.GeneratePdf(reservation, client.FullName, $"{room.RoomType.Name}, {room.Number}"),
            "application/pdf");

        await email.SendAsync(client.Email, $"Booking confirmed {reservation.Code}", body, ct, new[] { attachment });
    }
}
