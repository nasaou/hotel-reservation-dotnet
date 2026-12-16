using Hotel.Domain.Ports.Persistence;
using Hotel.Domain;

namespace Hotel.Application.UseCases.Staff;

/// <summary>
/// Deleting an employee is allowed, except for the last administrator: without one, nobody could
/// manage the back office any more.
/// </summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class DeleteStaff(IUserRepository users, IUnitOfWork uow)
{
    public async Task CallAsync(int userId, CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(userId, ct)
                   ?? throw new InvalidRequest("Unknown employee.");
        if (user.IsAdmin && await users.CountAdminsAsync(ct) <= 1)
            throw new RuleViolation("Cannot delete the last administrator.");
        users.Remove(user);
        await uow.SaveChangesAsync(ct);
    }
}
