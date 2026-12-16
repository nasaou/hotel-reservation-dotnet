using Hotel.Domain.Models.Reporting;
using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain.Ports.Platform;
using Hotel.Domain;

namespace Hotel.Application.UseCases.Reporting;

/// <summary>
/// The back-office dashboard: occupancy, arrivals and departures today, revenue over 30 days,
/// and the alerts that need a human. Everything comes from the read port, so this use case never
/// touches a reservation aggregate.
/// </summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class BuildDashboard(IDashboardQueries queries, IClock clock)
{
    public async Task<DashboardReport> CallAsync(CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(clock.UtcNow);
        var activeRooms = await queries.CountRoomsAsync(true, ct);
        var tonight = await queries.StaysOverlappingAsync(StayPeriod.Create(today, today.AddDays(1)), ct);
        var occupied = tonight.Count(s => s.Status is ReservationStatus.Confirmed or ReservationStatus.CheckedIn);
        var arrivals = tonight.Count(s => s.CheckIn == today);

        var all = await queries.AllStaysAsync(ct);
        var departures = all.Count(s => s.CheckOut == today && s.Status != ReservationStatus.Cancelled);
        var revenue = await queries.RevenueSinceAsync(clock.UtcNow.AddDays(-30), ct);
        var byStatus = all.GroupBy(s => s.Status).ToDictionary(g => g.Key, g => g.Count());

        var stats = new DashboardStats(activeRooms, occupied,
            activeRooms == 0 ? 0 : occupied / (double)activeRooms,
            arrivals, departures, revenue, byStatus);

        return new DashboardReport(stats, await AlertsAsync(today, ct));
    }

    private async Task<List<Alert>> AlertsAsync(DateOnly today, CancellationToken ct)
    {
        var alerts = new List<Alert>();

        // Arriving within two days with nothing paid yet.
        var soon = await queries.StaysOverlappingAsync(StayPeriod.Create(today, today.AddDays(3)), ct);
        foreach (var stay in soon.Where(s => s.CheckIn >= today && s.CheckIn <= today.AddDays(2)
                                             && s.Status is ReservationStatus.Pending or ReservationStatus.Confirmed
                                             && s.AmountPaid == 0))
            alerts.Add(new Alert("warning", $"{stay.Code} arrives {stay.CheckIn:yyyy-MM-dd} with no payment yet."));

        // Still checked in after their check-out day.
        var inHouse = await queries.StaysWithStatusAsync(ReservationStatus.CheckedIn, ct);
        foreach (var stay in inHouse.Where(s => s.CheckOut < today))
            alerts.Add(new Alert("danger", $"{stay.Code} should have checked out on {stay.CheckOut:yyyy-MM-dd}."));

        var inactive = await queries.CountRoomsAsync(false, ct);
        if (inactive > 0) alerts.Add(new Alert("info", $"{inactive} room(s) are out of service."));

        return alerts;
    }
}
