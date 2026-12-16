namespace Hotel.Domain.Ports.Platform;

/// A file sent along with an email (for example the PDF voucher).
public record EmailAttachment(string FileName, byte[] Content, string ContentType);

// PORT (outbound): the domain says what it needs; an adapter in Hotel.Infrastructure provides it.
public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default,
        IReadOnlyList<EmailAttachment>? attachments = null);
}
