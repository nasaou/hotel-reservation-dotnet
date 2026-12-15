using Hotel.Domain;

namespace Hotel.Application.Abstractions;

public interface IVoucherGenerator
{
    byte[] GeneratePdf(Reservation reservation);
}
