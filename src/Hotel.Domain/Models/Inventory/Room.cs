namespace Hotel.Domain.Models.Inventory;

/// <summary>
/// A physical room. It knows its number and whether it is in service; the price and the capacity
/// belong to its <see cref="RoomType"/>.
/// </summary>
public sealed class Room
{
    private Room() { }                              // EF Core

    private Room(string number, int roomTypeId)
    {
        Number = number;
        RoomTypeId = roomTypeId;
    }

    public int Id { get; private set; }
    public string Number { get; private set; } = "";
    public int RoomTypeId { get; private set; }
    public RoomType? RoomType { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static Room Create(string number, int roomTypeId)
    {
        if (string.IsNullOrWhiteSpace(number)) throw new InvalidRequest("Room number is required.");
        if (roomTypeId <= 0) throw new InvalidRequest("A room needs a room type.");
        return new Room(number.Trim(), roomTypeId);
    }

    /// <summary>Out of service: it stops being offered, and existing reservations are not touched.</summary>
    public void TakeOutOfService() => IsActive = false;

    public void PutBackInService() => IsActive = true;
}
