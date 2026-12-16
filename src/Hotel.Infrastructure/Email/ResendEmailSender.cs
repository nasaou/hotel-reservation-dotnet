using Hotel.Domain.Ports.Platform;
using Resend;
// The Resend SDK has its own EmailAttachment, so ours gets an alias here.
using HotelAttachment = Hotel.Domain.Ports.Platform.EmailAttachment;

namespace Hotel.Infrastructure.Email;

public record ResendSettings(string ApiKey, string From)
{
    /// Reads RESEND_API_KEY (required, never stored anywhere else) and HOTEL_RESEND_FROM. Returns null when no key is set.
    public static ResendSettings? FromEnvironment()
    {
        var key = Environment.GetEnvironmentVariable("RESEND_API_KEY");
        if (string.IsNullOrWhiteSpace(key)) return null;
        return new ResendSettings(key, Environment.GetEnvironmentVariable("HOTEL_RESEND_FROM") ?? "onboarding@resend.dev");
    }
}

/// Always writes the log file, then sends through the Resend API. A mail failure is logged but never breaks a booking.
/// Depends on a single send delegate, not the whole SDK interface, so it is trivial to fake in tests.
// ADAPTER for IEmailSender (port in Hotel.Domain.Ports).
public class ResendEmailSender : IEmailSender
{
    private readonly Func<string, string, string, CancellationToken, IReadOnlyList<HotelAttachment>?, Task> _send;
    private readonly IEmailSender _log;

    public ResendEmailSender(Func<string, string, string, CancellationToken, IReadOnlyList<HotelAttachment>?, Task> send, IEmailSender log)
    {
        _send = send;
        _log = log;
    }

    public static ResendEmailSender Create(ResendSettings settings, IEmailSender log)
    {
        var client = ResendClient.Create(new ResendClientOptions { ApiToken = settings.ApiKey });
        return new ResendEmailSender(async (to, subject, body, ct, files) =>
        {
            var msg = new EmailMessage { From = settings.From, Subject = subject, TextBody = body };
            msg.To.Add(to);
            msg.Attachments ??= [];
            foreach (var a in files ?? [])
                msg.Attachments.Add(new Resend.EmailAttachment { Filename = a.FileName, Content = a.Content });
            await client.EmailSendAsync(msg, ct);
        }, log);
    }

    public async Task SendAsync(string to, string subject, string body, CancellationToken ct = default,
        IReadOnlyList<HotelAttachment>? attachments = null)
    {
        await _log.SendAsync(to, subject, body, ct, attachments);
        try
        {
            await _send(to, subject, body, ct, attachments);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            await _log.SendAsync(to, "[RESEND FAILED] " + subject, e.Message, CancellationToken.None);
        }
    }
}
