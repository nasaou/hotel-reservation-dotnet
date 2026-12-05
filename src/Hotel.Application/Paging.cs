using Hotel.Domain;

namespace Hotel.Application;

public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}

public record ReservationFilter(string? Text = null, ReservationStatus? Status = null,
    DateOnly? From = null, DateOnly? To = null, string SortBy = "checkin", bool Descending = false);
