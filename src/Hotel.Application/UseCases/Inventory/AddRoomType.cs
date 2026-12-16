using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain;

namespace Hotel.Application.UseCases.Inventory;

/// <summary>
/// Adding a room type. The price and the capacity are checked by the room type itself; this
/// use case only adds the rule that needs the table, which is "the name is already taken".
/// </summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
public class AddRoomType(IRoomTypeRepository types, IUnitOfWork uow)
{
    public async Task<RoomType> CallAsync(string name, string description, decimal price, int capacity,
        string? imagePath = null, CancellationToken ct = default)
    {
        var type = RoomType.Create(name, description, price, capacity, imagePath);
        if (await types.GetByNameAsync(type.Name, ct) != null)
            throw new RuleViolation("Room type already exists.");
        await types.AddAsync(type, ct);
        await uow.SaveChangesAsync(ct);
        return type;
    }
}
