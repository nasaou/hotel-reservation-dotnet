using Hotel.Application;
using Hotel.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Infrastructure;

public static class DependencyInjection
{
    /// One call wires everything for both presentation layers (MVC and WPF).
    public static IServiceCollection AddHotel(this IServiceCollection s, string sqlitePath, string emailLogPath)
    {
        s.AddDbContext<HotelDbContext>(o => o.UseSqlite($"Data Source={sqlitePath}"));
        s.AddScoped<IRoomRepository, RoomRepository>();
        s.AddScoped<IReservationRepository, ReservationRepository>();
        s.AddScoped<IClientRepository, ClientRepository>();
        s.AddScoped<IUnitOfWork, EfUnitOfWork>();
        s.AddSingleton<IClock, SystemClock>();
        s.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        s.AddSingleton<IEmailSender>(_ =>
        {
            var file = new FileEmailSender(emailLogPath);
            var smtp = SmtpSettings.FromEnvironment();          // null unless HOTEL_SMTP_HOST is set
            return smtp == null ? file : new SmtpEmailSender(smtp, file);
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
