using Hotel.Domain.Ports.Platform;

namespace Hotel.Infrastructure.Time;

/// <summary>
/// ADAPTER for <see cref="IClock"/>: the real wall clock.
/// Tests swap it for a fixed clock so "today" never changes under them.
/// </summary>
public class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
