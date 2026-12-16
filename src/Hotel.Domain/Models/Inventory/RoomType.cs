namespace Hotel.Domain.Models.Inventory;

/// <summary>
/// A room type: what a room is, what it costs a night, how many guests it takes. The price and
/// the capacity are the type's own rules, so they are checked here and not by the caller.
/// </summary>
public sealed class RoomType
{
    private RoomType() { }                          // EF Core

    private RoomType(string name, string description, decimal pricePerNight, int capacity, string? imagePath)
    {
        Name = name;
        Description = description;
        PricePerNight = pricePerNight;
        Capacity = capacity;
        ImagePath = imagePath;
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public decimal PricePerNight { get; private set; }
    public int Capacity { get; private set; }
    public string? ImagePath { get; private set; }

    public static RoomType Create(string name, string description, decimal pricePerNight, int capacity,
        string? imagePath = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new InvalidRequest("Name is required.");
        if (pricePerNight <= 0) throw new InvalidRequest("Price must be positive.");
        if (capacity < 1) throw new InvalidRequest("Capacity must be at least 1.");
        return new RoomType(name.Trim(), (description ?? "").Trim(), pricePerNight, capacity, imagePath);
    }

    public void ChangePrice(decimal pricePerNight)
    {
        if (pricePerNight <= 0) throw new InvalidRequest("Price must be positive.");
        PricePerNight = pricePerNight;
    }
}
