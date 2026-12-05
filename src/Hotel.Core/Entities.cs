namespace Hotel.Core.Models;

public enum UserRole { Admin, Employee }
public enum ReservationStatus { Pending, Confirmed, CheckedIn, CheckedOut, Cancelled }
public enum PaymentMethod { Cash, Card, Transfer }

public class AppUser            // back-office staff
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string FullName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; } = UserRole.Employee;
}

public class Client             // front-office customers
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public List<Reservation> Reservations { get; set; } = new();
}

public class RoomType
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal PricePerNight { get; set; }
    public int Capacity { get; set; }
    public string? ImagePath { get; set; }
    public List<Room> Rooms { get; set; } = new();
}

public class Room
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public int RoomTypeId { get; set; }
    public RoomType? RoomType { get; set; }
    public bool IsActive { get; set; } = true;   // false = out of service
}

public class Reservation
{
    public int Id { get; set; }
    public string Code { get; set; } = "";       // goes into the QR code / voucher
    public int ClientId { get; set; }
    public Client? Client { get; set; }
    public int RoomId { get; set; }
    public Room? Room { get; set; }
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }       // exclusive: guest leaves this morning
    public decimal TotalPrice { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public List<Payment> Payments { get; set; } = new();
}

public class Payment
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public DateTime PaidAtUtc { get; set; } = DateTime.UtcNow;
}
