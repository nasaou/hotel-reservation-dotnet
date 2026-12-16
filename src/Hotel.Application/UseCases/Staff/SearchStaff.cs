using Hotel.Domain.Models.Staff;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain;

namespace Hotel.Application.UseCases.Staff;

// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class SearchStaff(IUserRepository users)
{
    public Task<Page<AppUser>> CallAsync(string? text, int page = 1, int pageSize = 20, CancellationToken ct = default) =>
        users.SearchAsync(string.IsNullOrWhiteSpace(text) ? null : text, page, pageSize, ct);
}
