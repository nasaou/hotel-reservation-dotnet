using Hotel.Domain.Ports.Persistence;
using Hotel.Domain;

namespace Hotel.Application.UseCases.Inventory;

/// <summary>The nightly rate of an existing room type.</summary>
// INBOUND PORT: the screens (Web, WPF) call CallAsync. Outbound needs arrive as Hotel.Domain.Ports interfaces.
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
