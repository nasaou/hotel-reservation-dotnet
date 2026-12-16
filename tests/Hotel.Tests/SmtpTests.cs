using Hotel.Infrastructure.Email;
using Xunit;

[Collection("Env")]
public class SmtpTests
{
    [Fact] public async Task Smtp_failure_is_logged_and_does_not_throw()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mail-{Guid.NewGuid():N}.log");
        var sender = new SmtpEmailSender(new SmtpSettings("127.0.0.1", 1, null, null, "a@b.c", false), new FileEmailSender(path));
        await sender.SendAsync("x@y.z", "Hello", "body");          // nothing listens on port 1
        var text = await File.ReadAllTextAsync(path);
        Assert.Contains("TO:x@y.z | Hello", text);
        Assert.Contains("[SMTP FAILED] Hello", text);
        File.Delete(path);
    }

    [Fact] public void No_host_means_log_file_mode()
    {
        Environment.SetEnvironmentVariable("HOTEL_SMTP_HOST", null);
        Assert.Null(SmtpSettings.FromEnvironment());
    }
}
