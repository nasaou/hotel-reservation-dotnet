using Hotel.Application.Abstractions;
using Hotel.Domain;
using Hotel.Domain.Inventory;
using Hotel.Domain.Inventory.Ports;

namespace Hotel.Application.Inventory;

/// <summary>
/// Adding a room type. The price and the capacity are checked by the room type itself; this
/// use case only adds the rule that needs the table, which is "the name is already taken".
/// </summary>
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
