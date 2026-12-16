using Hotel.Domain.Ports.Platform;

namespace Hotel.Infrastructure.Email;

/// <summary>
/// ADAPTER for <see cref="IEmailSender"/>: appends each email to a log file. Nothing goes over
/// the network. It is the default, and the SMTP and Resend adapters write here first.
/// </summary>
public class FileEmailSender(string logPath) : IEmailSender
{
    // One writer at a time, so two bookings never interleave their lines.
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public async Task SendAsync(string to, string subject, string body, CancellationToken ct = default,
        IReadOnlyList<EmailAttachment>? attachments = null)
    {
        await Gate.WaitAsync(ct);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(logPath))!);
            var files = attachments is { Count: > 0 }
                ? $" | attachments: {string.Join(", ", attachments.Select(a => a.FileName))}"
                : "";
            await File.AppendAllTextAsync(logPath,
                $"[{DateTime.UtcNow:O}] TO:{to} | {subject} | {body}{files}{Environment.NewLine}", ct);
        }
        finally { Gate.Release(); }
    }
}
