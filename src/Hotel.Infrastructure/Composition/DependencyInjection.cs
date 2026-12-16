using Hotel.Application.UseCases.Clients;
using Hotel.Application.UseCases.Inventory;
using Hotel.Application.UseCases.Reporting;
using Hotel.Application.UseCases.Reservations;
using Hotel.Application.UseCases.Staff;
using Hotel.Domain.Ports.Documents;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain.Ports.Platform;
using Hotel.Infrastructure.Documents;
using Hotel.Infrastructure.Email;
using Hotel.Infrastructure.Persistence;
using Hotel.Infrastructure.Persistence.Queries;
using Hotel.Infrastructure.Persistence.Repositories;
using Hotel.Infrastructure.Security;
using Hotel.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Infrastructure.Composition;

/// <summary>
/// THE COMPOSITION ROOT. This is the only place that knows which adapter plugs into which port.
/// Everything else depends on interfaces, so swapping SQLite for PostgreSQL, or SMTP for Resend,
/// is a change in this file and nowhere else (dependency inversion).
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// One call wires everything for both screens (MVC and WPF).
    /// Database: SQLite by default (file at sqlitePath). Set HOTEL_DB_PROVIDER=postgres and
    /// HOTEL_DB_CONNECTION to use PostgreSQL instead.
    /// </summary>
    public static IServiceCollection AddHotel(this IServiceCollection services, string sqlitePath, string emailLogPath)
    {
        return services
            .AddPersistenceAdapters(sqlitePath)
            .AddPlatformAdapters(emailLogPath)
            .AddDocumentAdapters()
            .AddUseCases();
    }

    // ---- driven adapters: database -------------------------------------------------------
    private static IServiceCollection AddPersistenceAdapters(this IServiceCollection s, string sqlitePath)
    {
        var provider = Environment.GetEnvironmentVariable("HOTEL_DB_PROVIDER")?.Trim().ToLowerInvariant();
        s.AddDbContext<HotelDbContext>(o =>
        {
            if (provider == "postgres")
                o.UseNpgsql(Environment.GetEnvironmentVariable("HOTEL_DB_CONNECTION")
                    ?? "Host=localhost;Port=5432;Database=hotel;Username=hotel;Password=hotel");
            else
                o.UseSqlite($"Data Source={sqlitePath}");
        });

        // port  ->  adapter
        s.AddScoped<IRoomRepository, RoomRepository>();
        s.AddScoped<IRoomTypeRepository, RoomTypeRepository>();
        s.AddScoped<IReservationRepository, ReservationRepository>();
        s.AddScoped<IClientRepository, ClientRepository>();
        s.AddScoped<IUserRepository, UserRepository>();
        s.AddScoped<IDashboardQueries, DashboardQueries>();
        s.AddScoped<IReservationReportReader, ReservationReportReader>();
        s.AddScoped<IUnitOfWork, EfUnitOfWork>();
        s.AddSingleton<IDatabaseInitializer, DatabaseInitializer>();
        return s;
    }

    // ---- driven adapters: clock, passwords, email ----------------------------------------
    private static IServiceCollection AddPlatformAdapters(this IServiceCollection s, string emailLogPath)
    {
        s.AddSingleton<IClock, SystemClock>();
        s.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        s.AddSingleton<IEmailSender>(_ => ChooseEmailSender(emailLogPath));
        return s;
    }

    // The email adapter is picked by configuration. The file adapter always runs, so a mail
    // can be read in the log even when the real provider fails.
    private static IEmailSender ChooseEmailSender(string emailLogPath)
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
    }

    // ---- driven adapters: PDF, Excel, CSV ------------------------------------------------
    private static IServiceCollection AddDocumentAdapters(this IServiceCollection s)
    {
        s.AddSingleton<QrCoderGenerator>();                 // helper of the voucher, not a port
        s.AddSingleton<IVoucherGenerator, QuestPdfVoucherGenerator>();
        s.AddSingleton<IReservationExcelExporter, ClosedXmlReservationExporter>();
        s.AddSingleton<IReservationCsvExporter, CsvReservationExporter>();
        s.AddSingleton<IRoomTypeCsvReader, RoomTypeCsvReader>();
        return s;
    }

    // ---- inbound side: one class per use case --------------------------------------------
    private static IServiceCollection AddUseCases(this IServiceCollection s)
    {
        // Reservations
        s.AddScoped<FindAvailableRooms>();
        s.AddScoped<BookRoom>();
        s.AddScoped<CancelReservation>();
        s.AddScoped<ChangeReservationStatus>();
        s.AddScoped<RecordPayment>();
        s.AddScoped<SearchReservations>();
        s.AddScoped<GetReservationForClient>();
        s.AddScoped<ListReservationsForClient>();
        s.AddScoped<GetReservationVoucher>();

        // Clients
        s.AddScoped<RegisterClient>();
        s.AddScoped<SignInClient>();
        s.AddScoped<CreateClient>();
        s.AddScoped<UpdateClient>();
        s.AddScoped<DeleteClient>();
        s.AddScoped<SearchClients>();

        // Inventory
        s.AddScoped<ListRoomTypes>();
        s.AddScoped<ListRooms>();
        s.AddScoped<AddRoomType>();
        s.AddScoped<ChangeRoomTypePrice>();
        s.AddScoped<AddRoom>();
        s.AddScoped<SetRoomActive>();

        // Staff
        s.AddScoped<CreateStaff>();
        s.AddScoped<SignInStaff>();
        s.AddScoped<SearchStaff>();
        s.AddScoped<DeleteStaff>();

        // Reporting
        s.AddScoped<BuildDashboard>();
        s.AddScoped<ExportReservationsCsv>();
        s.AddScoped<ExportReservationsExcel>();
        s.AddScoped<ImportRoomTypesCsv>();
        return s;
    }
}
