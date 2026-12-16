using Hotel.Domain.Models.Clients;
using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Models.Reservations;

namespace Hotel.Application.UseCases.Reservations;

/// <summary>
/// The words of the "your booking is confirmed" email. Kept apart from <see cref="BookRoom"/>
/// so a wording change never touches the booking rules (single responsibility).
/// </summary>
public record BookingConfirmationEmail(string Subject, string Body)
{
    public static BookingConfirmationEmail For(Reservation reservation, Client client, Room room)
    {
        var body = $"Hello {client.FullName},\n\nYour booking is confirmed.\n\n" +
                   $"Reservation code: {reservation.Code}\n" +
                   $"Room: {room.Number} ({room.RoomType!.Name})\n" +
                   $"Check-in: {reservation.CheckIn:yyyy-MM-dd}\nCheck-out: {reservation.CheckOut:yyyy-MM-dd}\n" +
                   $"Nights: {reservation.Nights}\nTotal: {reservation.TotalPrice:0.00}\n\n" +
                   "Your PDF voucher is attached. Show its QR code at reception.\n\nHotel ISGI Azli";

        return new BookingConfirmationEmail($"Booking confirmed {reservation.Code}", body);
    }
}
