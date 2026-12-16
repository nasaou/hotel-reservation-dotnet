namespace Hotel.Domain.Ports.Platform;

// PORT (outbound): the domain says what it needs; an adapter in Hotel.Infrastructure provides it.
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}
