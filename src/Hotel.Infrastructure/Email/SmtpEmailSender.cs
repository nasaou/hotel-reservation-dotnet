using System.Net.Mail;
using System.Net;
using Hotel.Domain.Ports.Platform;

namespace Hotel.Infrastructure.Email;

public record SmtpSettings(string Host, int Port, string? User, string? Password, string From, bool UseSsl)
{
    /// Reads HOTEL_SMTP_HOST / _PORT / _USER / _PASSWORD / _FROM / _SSL. Returns null when no host is set (log-file mode).
    public static SmtpSettings? FromEnvironment()
    {
        var host = Environment.GetEnvironmentVariable("HOTEL_SMTP_HOST");
        if (string.IsNullOrWhiteSpace(host)) return null;
        var port = int.TryParse(Environment.GetEnvironmentVariable("HOTEL_SMTP_PORT"), out var p) ? p : 587;
        var user = Environment.GetEnvironmentVariable("HOTEL_SMTP_USER");
        return new SmtpSettings(host, port, user, Environment.GetEnvironmentVariable("HOTEL_SMTP_PASSWORD"),
            Environment.GetEnvironmentVariable("HOTEL_SMTP_FROM") ?? user ?? "noreply@hotel.local",
            Environment.GetEnvironmentVariable("HOTEL_SMTP_SSL") != "false");
    }
}

/// Always writes the log file, then also sends by SMTP. A mail failure is logged but never breaks a booking.
// ADAPTER for IEmailSender (port in Hotel.Domain.Ports).
public class SmtpEmailSender(SmtpSettings settings, IEmailSender log) : IEmailSender
{
    public async Task SendAsync(string to, string subject, string body, CancellationToken ct = default,
        IReadOnlyList<EmailAttachment>? attachments = null)
    {
        await log.SendAsync(to, subject, body, ct, attachments);
        try
        {
            using var client = new SmtpClient(settings.Host, settings.Port) { EnableSsl = settings.UseSsl, Timeout = 10000 };
            if (!string.IsNullOrEmpty(settings.User)) client.Credentials = new NetworkCredential(settings.User, settings.Password);
            using var msg = new MailMessage(settings.From, to, subject, body);
            foreach (var a in attachments ?? [])
                msg.Attachments.Add(new Attachment(new MemoryStream(a.Content), a.FileName, a.ContentType));
            await client.SendMailAsync(msg, ct);
        }
        catch (Exception e) when (e is SmtpException or InvalidOperationException or FormatException or OperationCanceledException or System.Net.Sockets.SocketException)
        {
            await log.SendAsync(to, "[SMTP FAILED] " + subject, e.Message, CancellationToken.None);
        }
    }
}
