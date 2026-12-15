namespace Hotel.Application.Abstractions;

/// A file sent along with an email (for example the PDF voucher).
public record EmailAttachment(string FileName, byte[] Content, string ContentType);

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default,
        IReadOnlyList<EmailAttachment>? attachments = null);
}
