using Hotel.Application;
using Hotel.Application.Abstractions;
using Hotel.Application.Reservations;
using Hotel.Domain.Reservations.Ports;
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

        // One adapter per aggregate. Each one implements the whole port for its table.
        s.AddScoped<IRoomRepository, RoomRepository>();
        s.AddScoped<IReservationRepository, ReservationRepository>();
        s.AddScoped<IClientRepository, ClientRepository>();
        s.AddScoped<IUserRepository, UserRepository>();
        s.AddScoped<IRoomTypeRepository, RoomTypeRepository>();
        s.AddScoped<IPaymentRepository, PaymentRepository>();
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
        s.AddSingleton<QrCoderGenerator>();
        s.AddSingleton<IVoucherGenerator, QuestPdfVoucherGenerator>();
        s.AddSingleton<IReservationExcelExporter, ClosedXmlReservationExporter>();
        s.AddSingleton<IDatabaseInitializer, DatabaseInitializer>();

        // Reservations: one class per use case, resolved by the screens.
        s.AddScoped<FindAvailableRooms>();
        s.AddScoped<BookRoom>();
        s.AddScoped<CancelReservation>();
        s.AddScoped<ChangeReservationStatus>();
        s.AddScoped<RecordPayment>();
        s.AddScoped<SearchReservations>();
        s.AddScoped<GetReservationForClient>();
        s.AddScoped<ListReservationsForClient>();
        s.AddScoped<GetReservationVoucher>();

        // The rest of the app, still on the service-per-area shape.
        s.AddScoped<StaffService>();
        s.AddScoped<ClientAdminService>();
        s.AddScoped<CatalogService>();
        s.AddScoped<DashboardService>();
        s.AddScoped<DataExchangeService>();
        s.AddScoped<ClientAccountService>();
        return s;
    }
}
