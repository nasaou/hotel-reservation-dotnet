using Hotel.Domain.Models.Reservations;

namespace Hotel.Domain.Models.Reporting;

/// <summary>The numbers the back-office dashboard shows for today.</summary>
public record DashboardStats(int ActiveRooms, int OccupiedTonight, double OccupancyRate, int ArrivalsToday,
    int DeparturesToday, decimal RevenueLast30Days, IReadOnlyDictionary<ReservationStatus, int> ByStatus);

/// <summary>One line the back office should look at, with a level the screen turns into a colour.</summary>
public record Alert(string Level, string Message);

public record DashboardReport(DashboardStats Stats, IReadOnlyList<Alert> Alerts);

/// <summary>Just enough of a stay to count it: the dashboard never needs the guest or the room.</summary>
public record StaySummary(string Code, ReservationStatus Status, DateOnly CheckIn, DateOnly CheckOut,
    decimal AmountPaid);

/// <summary>One row of the reservation export, flat and free of entities.</summary>
public record ReservationReportLine(string Code, string ClientName, string ClientEmail, string RoomNumber,
    DateOnly CheckIn, DateOnly CheckOut, int Nights, decimal Total, decimal Paid, ReservationStatus Status);
