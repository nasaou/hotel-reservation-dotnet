namespace Hotel.Domain;

public enum UserRole { Admin, Employee }
public enum ReservationStatus { Pending, Confirmed, CheckedIn, CheckedOut, Cancelled }
public enum PaymentMethod { Cash, Card, Transfer }

/// Back-office staff account.
public class AppUser
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string FullName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; } = UserRole.Employee;
}

/// Front-office customer account.
public class Client
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}

public class RoomType
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal PricePerNight { get; set; }
    public int Capacity { get; set; }
    public string? ImagePath { get; set; }
}

public class Room
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public int RoomTypeId { get; set; }
    public RoomType? RoomType { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Reservation
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public int ClientId { get; set; }
    public Client? Client { get; set; }
    public int RoomId { get; set; }
    public Room? Room { get; set; }
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }   // exclusive
    public decimal TotalPrice { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;
    public DateTime CreatedAtUtc { get; set; }
    public List<Payment> Payments { get; set; } = new();

    public int Nights => CheckOut.DayNumber - CheckIn.DayNumber;
}

public class Payment
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public DateTime PaidAtUtc { get; set; }
}
