using Hotel.Domain.Ports.Documents;

namespace Hotel.Application.UseCases.Reservations;

/// <summary>The PDF voucher, and only for the guest who owns the booking.</summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class GetReservationVoucher(GetReservationForClient owned, IVoucherGenerator voucher)
{
    public async Task<byte[]?> CallAsync(int reservationId, int clientId, CancellationToken ct = default)
    {
        var reservation = await owned.CallAsync(reservationId, clientId, ct);
        if (reservation == null) return null;
        return voucher.GeneratePdf(reservation, reservation.Client?.FullName ?? "",
            $"{reservation.Room?.RoomType?.Name}, {reservation.Room?.Number}");
    }
}
