namespace Hotel.Domain;

/// <summary>
/// One page of a list plus the total count, so a screen can say "page 2 of 7" without asking
/// for every row. It lives in the domain because the repository ports return it.
/// </summary>
public record Page<T>(IReadOnlyList<T> Items, int Total, int PageNumber, int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}
