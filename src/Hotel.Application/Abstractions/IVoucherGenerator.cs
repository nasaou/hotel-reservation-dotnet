namespace Hotel.Application.Abstractions;

/// <summary>The booking voucher as a PDF. The document needs the guest and room names, which
/// belong to other aggregates, so they are passed in rather than read off the reservation.</summary>
public interface IVoucherGenerator
{
    byte[] GeneratePdf(Hotel.Domain.Reservations.Reservation reservation, string guestName, string roomLabel);
}
