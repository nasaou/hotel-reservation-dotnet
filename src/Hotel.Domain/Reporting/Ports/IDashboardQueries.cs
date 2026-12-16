using Hotel.Domain.Reservations;

namespace Hotel.Domain.Reporting.Ports;

/// <summary>
/// The read side of the dashboard. It answers with counts and small summaries, never with the
/// reservation aggregate, so the reporting screens cannot accidentally change a stay.
/// </summary>
public interface IDashboardQueries
{
    Task<int> CountRoomsAsync(bool active, CancellationToken ct = default);

    /// <summary>Non-cancelled stays overlapping <paramref name="period"/>.</summary>
    Task<List<StaySummary>> StaysOverlappingAsync(StayPeriod period, CancellationToken ct = default);

    Task<List<StaySummary>> StaysWithStatusAsync(ReservationStatus status, CancellationToken ct = default);

    Task<List<StaySummary>> AllStaysAsync(CancellationToken ct = default);

    /// <summary>Money received since <paramref name="sinceUtc"/>, for the revenue figure.</summary>
    Task<decimal> RevenueSinceAsync(DateTime sinceUtc, CancellationToken ct = default);
}
