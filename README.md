# Hotel Reservation System - Mini-Projet DotNet

Back office (WPF) + front office (ASP.NET Core MVC) on one shared library. SQLite + EF Core.

## Architecture (Clean Architecture)

```
Hotel.Domain          entities and business rules (no dependencies)
Hotel.Application     use cases (services) and ports (interfaces); depends on Domain only
Hotel.Infrastructure  EF Core/SQLite, QuestPDF, QRCoder, ClosedXML, email; implements the ports
Hotel.Web (MVC)       front office  \  both are thin: they only call Application services
Hotel.Wpf             back office   /  and are wired together in their composition root
Hotel.Tests           xUnit tests (26)
```

Dependencies point inward. Presentation never touches EF Core. SOLID in practice: one responsibility per service
(BookingService, StaffService, CatalogService, ...), ports for everything external (IEmailSender, IVoucherGenerator,
IClock, repositories) so they can be replaced or faked in tests, constructor injection everywhere.

## Features vs brief

| Brief | Where |
|---|---|
| CRUD employees, clients, room types, rooms, reservations, payments | WPF tabs + `StaffService`, `ClientAdminService`, `CatalogService`, `ReservationAdminService` |
| Availability | no double booking (`StayRules`), rooms can be put out of service |
| Alerts, dashboards | `DashboardService` (occupancy, arrivals, departures, revenue, alerts) |
| Excel / CSV import and export | `DataExchangeService`, ClosedXML |
| QR code + PDF voucher | `QuestPdfVoucherGenerator` (QR holds the reservation code) |
| Email notification, async | `IEmailSender`; log file by default, SMTP through environment variables |
| Authentication | cookie auth (MVC), staff login (WPF), PBKDF2 password hashes |
| Search, filter, sort, pagination | `ReservationFilter` + `PagedResult` (reservations, clients, staff) |
| Log files | `emails.log`, `app.log` |

## Run (Windows)

Install the **.NET 10 SDK** (https://dotnet.microsoft.com/download), then in this folder:

```
dotnet test                                  # 26 tests should pass
dotnet run --project src/Hotel.Web           # front office: http://localhost:5077
dotnet run --project src/Hotel.Wpf           # back office window
```

Demo staff login: `admin@hotel.local` / `Admin12345` (change it in Employees after the first login).

The first start creates the database and demo rooms. Data lives in:
- Web: `src/Hotel.Web/App_Data/` (`hotel.db`, `logs/emails.log`, `logs/app.log`)
- WPF: `%LocalAppData%\HotelApp\` (`hotel.db`, `emails.log`, `app.log`)

The two apps use separate databases by default. To share one, set `HOTEL_DATA_DIR` for WPF and copy/point the web `App_Data` to the same folder.

### Real emails (optional)
Without settings, confirmation emails are written to `emails.log`. To send for real, set before starting:
`HOTEL_SMTP_HOST`, `HOTEL_SMTP_PORT` (587), `HOTEL_SMTP_USER`, `HOTEL_SMTP_PASSWORD`, `HOTEL_SMTP_FROM`, `HOTEL_SMTP_SSL` (false to disable).
A failed send is written to the log and never blocks a booking.

## Honest notes
- The WPF windows were compiled and their logic is covered by tests, but they were written on Linux and have not been opened on Windows yet. First run on Windows may need small layout fixes.
- Sorting by price is not offered in lists (SQLite cannot sort decimals in SQL).
- Clients created by staff cannot log in until they register; clients register themselves on the website.
