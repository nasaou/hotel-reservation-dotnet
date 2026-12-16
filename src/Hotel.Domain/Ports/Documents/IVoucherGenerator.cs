using Hotel.Domain.Models.Reservations;

namespace Hotel.Domain.Ports.Documents;

/// <summary>The booking voucher as a PDF. The document needs the guest and room names, which
/// belong to other aggregates, so they are passed in rather than read off the reservation.</summary>
// PORT (outbound): the domain says what it needs; an adapter in Hotel.Infrastructure provides it.
public interface IVoucherGenerator
{
    byte[] GeneratePdf(Reservation reservation, string guestName, string roomLabel);
}
