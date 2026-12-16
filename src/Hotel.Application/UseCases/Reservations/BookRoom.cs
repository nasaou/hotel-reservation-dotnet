using Hotel.Domain.Models.Clients;
using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Ports.Documents;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain.Ports.Platform;

namespace Hotel.Application.UseCases.Reservations;

/// <summary>
/// "Book this room for these dates." One use case, in order: the client exists, the room exists
/// and is free, the reservation is created by the domain, saved once, and the guest is told.
/// </summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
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

    // Sending the mail is a side effect of booking, not part of it: the text lives in
    // BookingConfirmationEmail so this use case only decides WHEN to send.
    private async Task SendConfirmationAsync(Reservation reservation, Client client, Room room, CancellationToken ct)
    {
        var mail = BookingConfirmationEmail.For(reservation, client, room);
        var pdf = voucher.GeneratePdf(reservation, client.FullName, $"{room.RoomType!.Name}, {room.Number}");
        var attachment = new EmailAttachment($"voucher-{reservation.Code}.pdf", pdf, "application/pdf");

        await email.SendAsync(client.Email, mail.Subject, mail.Body, ct, new[] { attachment });
    }
}
