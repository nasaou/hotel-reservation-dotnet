using Hotel.Application.Abstractions;
using Hotel.Domain;
using Hotel.Domain.Reservations;
using Hotel.Domain.Reservations.Ports;

namespace Hotel.Application;

public record DashboardStats(int ActiveRooms, int OccupiedTonight, double OccupancyRate, int ArrivalsToday,
    int DeparturesToday, decimal RevenueLast30Days, IReadOnlyDictionary<ReservationStatus, int> ByStatus);

public record Alert(string Level, string Message);

/// Dashboard numbers and alerts for the back office.
public class DashboardService(IRoomRepository rooms, IReservationRepository reservations, IPaymentRepository payments, IClock clock)
{
    private DateOnly Today => DateOnly.FromDateTime(clock.UtcNow);

    public async Task<DashboardStats> GetStatsAsync(CancellationToken ct = default)
    {
        var activeRooms = (await rooms.ListAllAsync(ct)).Count(r => r.IsActive);
        var today = Today;
        var tonight = await reservations.ListOverlappingAsync(StayPeriod.Create(today, today.AddDays(1)), ct);
        var occupied = tonight.Count(r => r.Status is ReservationStatus.Confirmed or ReservationStatus.CheckedIn);
        var arrivals = tonight.Count(r => r.CheckIn == today);
        var all = await reservations.ListAsync(new ReservationQuery(), ct);
        var departures = all.Count(r => r.CheckOut == today && r.Status != ReservationStatus.Cancelled);
        var revenue = (await payments.ListSinceAsync(clock.UtcNow.AddDays(-30), ct)).Sum(p => p.Amount);
        var byStatus = all.GroupBy(r => r.Status).ToDictionary(g => g.Key, g => g.Count());
        return new DashboardStats(activeRooms, occupied, activeRooms == 0 ? 0 : occupied / (double)activeRooms,
            arrivals, departures, revenue, byStatus);
    }

    public async Task<List<Alert>> GetAlertsAsync(CancellationToken ct = default)
    {
        var today = Today;
        var alerts = new List<Alert>();
        var soon = await reservations.ListOverlappingAsync(StayPeriod.Create(today, today.AddDays(3)), ct);
        foreach (var r in soon.Where(r => r.CheckIn >= today && r.CheckIn <= today.AddDays(2)
                                          && r.Status is ReservationStatus.Pending or ReservationStatus.Confirmed))
            if (r.AmountPaid == 0)
                alerts.Add(new Alert("warning", $"{r.Code} arrives {r.CheckIn:yyyy-MM-dd} with no payment yet."));

        var all = await reservations.ListAsync(new ReservationQuery(Status: ReservationStatus.CheckedIn), ct);
        foreach (var r in all.Where(r => r.CheckOut < today))
            alerts.Add(new Alert("danger", $"{r.Code} should have checked out on {r.CheckOut:yyyy-MM-dd}."));

        var inactive = (await rooms.ListAllAsync(ct)).Count(r => !r.IsActive);
        if (inactive > 0) alerts.Add(new Alert("info", $"{inactive} room(s) are out of service."));
        return alerts;
    }
}
