namespace Hotel.Application.Abstractions;

public interface IClock
{
    DateTime UtcNow { get; }
}
