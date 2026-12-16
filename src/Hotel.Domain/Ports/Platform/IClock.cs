namespace Hotel.Domain.Ports.Platform;

// PORT (outbound): the domain says what it needs; an adapter in Hotel.Infrastructure provides it.
public interface IClock
{
    DateTime UtcNow { get; }
}
