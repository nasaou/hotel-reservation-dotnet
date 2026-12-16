using Hotel.Domain;
using Hotel.Domain.Staff;
using Hotel.Domain.Staff.Ports;

namespace Hotel.Application.Staff;

public class SearchStaff(IUserRepository users)
{
    public Task<Page<AppUser>> CallAsync(string? text, int page = 1, int pageSize = 20, CancellationToken ct = default) =>
        users.SearchAsync(string.IsNullOrWhiteSpace(text) ? null : text, page, pageSize, ct);
}
