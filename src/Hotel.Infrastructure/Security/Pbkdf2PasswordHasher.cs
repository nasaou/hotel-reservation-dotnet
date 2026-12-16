using System.Security.Cryptography;
using Hotel.Domain.Ports.Platform;

namespace Hotel.Infrastructure.Security;

/// <summary>
/// ADAPTER for <see cref="IPasswordHasher"/>: PBKDF2-SHA256 with a random salt per password.
/// Stored format: iterations.salt.hash (each part base64 except the iteration count).
/// </summary>
public class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int Iterations = 120_000;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public bool Verify(string password, string stored)
    {
        var parts = stored.Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations)) return false;

        var expected = Convert.FromBase64String(parts[2]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(parts[1]), iterations,
            HashAlgorithmName.SHA256, expected.Length);

        // Fixed-time compare, so the time taken does not leak how many bytes matched.
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
