using Hotel.Domain;

namespace Hotel.Application.Abstractions;

public interface IReservationExcelExporter
{
    byte[] Export(IEnumerable<Reservation> reservations);
}
