using Hotel.Application.Abstractions;
using Hotel.Domain;
using Hotel.Domain.Inventory.Ports;

namespace Hotel.Application.Inventory;

/// <summary>The nightly rate of an existing room type.</summary>
public class ChangeRoomTypePrice(IRoomTypeRepository types, IUnitOfWork uow)
{
    public async Task CallAsync(int roomTypeId, decimal price, CancellationToken ct = default)
    {
        var type = await types.GetByIdAsync(roomTypeId, ct)
                   ?? throw new InvalidRequest("Unknown room type.");
        type.ChangePrice(price);
        await uow.SaveChangesAsync(ct);
    }
}
