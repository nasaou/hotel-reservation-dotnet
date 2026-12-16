using Hotel.Domain.Ports.Platform;
using Hotel.Infrastructure.Composition;
using Hotel.Infrastructure.Email;
using Hotel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Tests;

/// Env-var based provider selection. Runs in the same collection as SmtpTests to avoid parallel env races.
[Collection("Env")]
public class EmailProviderTests : IDisposable
{
    public EmailProviderTests() => Clear();

    public void Dispose() => Clear();

    private static void Clear()
    {
        foreach (var v in new[] { "HOTEL_EMAIL_PROVIDER", "HOTEL_DB_PROVIDER", "HOTEL_DB_CONNECTION",
                                  "HOTEL_SMTP_HOST", "HOTEL_SMTP_PORT", "HOTEL_SMTP_USER", "HOTEL_SMTP_PASSWORD",
                                  "HOTEL_SMTP_FROM", "HOTEL_SMTP_SSL", "RESEND_API_KEY", "HOTEL_RESEND_FROM" })
            Environment.SetEnvironmentVariable(v, null);
    }

    private static ServiceProvider Build()
    {
        var sc = new ServiceCollection();
        sc.AddHotel(Path.Combine(Path.GetTempPath(), "t.db"), Path.Combine(Path.GetTempPath(), "t-mail.log"));
        return sc.BuildServiceProvider();
    }

    [Fact] public void No_env_means_sqlite_and_file_log()
    {
        using var sp = Build();
        Assert.IsType<FileEmailSender>(sp.GetRequiredService<IEmailSender>());
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelDbContext>();
        Assert.Contains("Sqlite", db.Database.ProviderName);
    }

    [Fact] public void Smtp_host_selects_smtp_by_default()
    {
        Environment.SetEnvironmentVariable("HOTEL_SMTP_HOST", "localhost");
        Environment.SetEnvironmentVariable("HOTEL_SMTP_PORT", "1025");
        using var sp = Build();
        Assert.IsType<SmtpEmailSender>(sp.GetRequiredService<IEmailSender>());
    }

    [Fact] public void Resend_provider_selects_resend_sender()
    {
        Environment.SetEnvironmentVariable("HOTEL_EMAIL_PROVIDER", "resend");
        Environment.SetEnvironmentVariable("RESEND_API_KEY", "re_test_dummy");
        using var sp = Build();
        Assert.IsType<ResendEmailSender>(sp.GetRequiredService<IEmailSender>());
    }

    [Fact] public void Resend_provider_without_key_falls_back_to_file()
    {
        Environment.SetEnvironmentVariable("HOTEL_EMAIL_PROVIDER", "resend");
        using var sp = Build();
        Assert.IsType<FileEmailSender>(sp.GetRequiredService<IEmailSender>());
    }

    [Fact] public void Postgres_provider_selects_npgsql()
    {
        Environment.SetEnvironmentVariable("HOTEL_DB_PROVIDER", "postgres");
        using var sp = Build();
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HotelDbContext>();
        Assert.Contains("Npgsql", db.Database.ProviderName);
    }

    [Fact] public async Task Resend_failure_is_logged_and_does_not_throw()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mail-{Guid.NewGuid():N}.log");
        var sender = new ResendEmailSender((_, _, _, _, _) => throw new InvalidOperationException("simulated API failure"), new FileEmailSender(path));
        await sender.SendAsync("x@y.z", "Hello", "body");
        var text = await File.ReadAllTextAsync(path);
        Assert.Contains("TO:x@y.z | Hello", text);
        Assert.Contains("[RESEND FAILED] Hello", text);
        File.Delete(path);
    }

}
