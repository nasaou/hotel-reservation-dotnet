using System.Security.Cryptography;
using Hotel.Application.Abstractions;

namespace Hotel.Infrastructure;

public class SystemClock : IClock { public DateTime UtcNow => DateTime.UtcNow; }

/// PBKDF2-SHA256, random salt per password. Format: iterations.salt.hash (base64).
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
        var p = stored.Split('.');
        if (p.Length != 3 || !int.TryParse(p[0], out var it)) return false;
        var expected = Convert.FromBase64String(p[2]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(p[1]), it, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}

/// Default email sender: appends to a log file. Nothing is sent over the network.
/// A real SMTP sender can replace it behind the same IEmailSender interface.
public class FileEmailSender(string logPath) : IEmailSender
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    public async Task SendAsync(string to, string subject, string body, CancellationToken ct = default,
        IReadOnlyList<EmailAttachment>? attachments = null)
    {
        await Gate.WaitAsync(ct);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(logPath))!);
            await File.AppendAllTextAsync(logPath,
                $"[{DateTime.UtcNow:O}] TO:{to} | {subject} | {body}" +
                (attachments is { Count: > 0 } ? $" | attachments: {string.Join(", ", attachments.Select(a => a.FileName))}" : "") + Environment.NewLine, ct);
        }
        finally { Gate.Release(); }
    }
}
