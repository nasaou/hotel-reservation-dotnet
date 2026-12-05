using Hotel.Application;
using Hotel.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Infrastructure;

public static class DependencyInjection
{
    /// One call wires everything for both presentation layers (MVC and WPF).
    /// Database: SQLite by default (file at sqlitePath); set HOTEL_DB_PROVIDER=postgres and
    /// HOTEL_DB_CONNECTION to use PostgreSQL instead (the provider is swappable by config only).
    public static IServiceCollection AddHotel(this IServiceCollection s, string sqlitePath, string emailLogPath)
    {
        var dbProvider = Environment.GetEnvironmentVariable("HOTEL_DB_PROVIDER")?.Trim().ToLowerInvariant();
        s.AddDbContext<HotelDbContext>(o =>
        {
            if (dbProvider == "postgres")
                o.UseNpgsql(Environment.GetEnvironmentVariable("HOTEL_DB_CONNECTION")
                    ?? "Host=localhost;Port=5432;Database=hotel;Username=hotel;Password=hotel");
            else
                o.UseSqlite($"Data Source={sqlitePath}");
        });
        s.AddScoped<IRoomRepository, RoomRepository>();
        s.AddScoped<IReservationRepository, ReservationRepository>();
        s.AddScoped<IClientRepository, ClientRepository>();
        s.AddScoped<IUnitOfWork, EfUnitOfWork>();
        s.AddSingleton<IClock, SystemClock>();
        s.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        s.AddSingleton<IEmailSender>(_ =>
        {
            var file = new FileEmailSender(emailLogPath);
            var provider = Environment.GetEnvironmentVariable("HOTEL_EMAIL_PROVIDER")?.Trim().ToLowerInvariant();
            var smtp = SmtpSettings.FromEnvironment();          // null unless HOTEL_SMTP_HOST is set
            var resend = ResendSettings.FromEnvironment();      // null unless RESEND_API_KEY is set
            return provider switch
            {
                "file" => file,
                "smtp" when smtp != null => new SmtpEmailSender(smtp, file),
                "resend" when resend != null => ResendEmailSender.Create(resend, file),
                // Default: SMTP when configured, else Resend when a key exists, else the log file.
                _ => smtp != null ? new SmtpEmailSender(smtp, file)
                    : resend != null ? ResendEmailSender.Create(resend, file)
                    : file,
            };
        });
        s.AddSingleton<IQrCodeGenerator, QrCoderGenerator>();
        s.AddSingleton<IVoucherGenerator, QuestPdfVoucherGenerator>();
        s.AddScoped<IUserRepository, UserRepository>();
        s.AddScoped<IClientQueries, ClientQueries>();
        s.AddScoped<IRoomTypeRepository, RoomTypeRepository>();
        s.AddScoped<IRoomCatalog, RoomCatalog>();
        s.AddScoped<IReservationQueries, ReservationQueries>();
        s.AddScoped<IPaymentRepository, PaymentRepository>();
        s.AddSingleton<IReservationExcelExporter, ClosedXmlReservationExporter>();
        s.AddScoped<StaffService>();
        s.AddScoped<ClientAdminService>();
        s.AddScoped<CatalogService>();
        s.AddScoped<ReservationAdminService>();
        s.AddScoped<DashboardService>();
        s.AddScoped<DataExchangeService>();
        s.AddScoped<BookingService>();
        s.AddScoped<ClientAccountService>();
        return s;
    }
}
