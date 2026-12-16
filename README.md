<p align="center"><a href="README.md">English</a> | <a href="README.fr.md">Français</a> | <a href="README.ar.md">العربية</a> | <a href="README.darija.md">الدارجة</a></p>

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/hero-dark.svg"><img alt="Hotel Reservation System: WPF and MVC on a shared core" src="docs/images/hero.svg" width="100%"></picture></p>

# Hotel Reservation System (Mini-Projet DotNet 2026/27)

A hotel needs two programs that share the same brain: a **desktop back office** for the staff (WPF) and a **website** for customers (ASP.NET Core MVC). Both only show screens. The real work (booking rules, payments, PDF, email, reports) lives in one shared library, so a rule is written once and works everywhere.

**In one sentence:** customers book rooms on the website, staff manage everything in the desktop app, and both read and write the same business logic.

## What it does

| For customers (website) | For staff (WPF back office) |
|---|---|
| Create an account and log in | Log in as employee |
| Search free rooms for chosen dates | Dashboard: occupancy, arrivals, departures, revenue, alerts |
| Book a room, get a confirmation email | Reservations: search, filter, sort, pages, check-in, check-out, cancel |
| Download a PDF voucher with a QR code | Record payments (never more than the balance) |
| See "my reservations" | Rooms and room types, put a room out of service |
| | Clients and employees: add, edit, delete |
| | Import room types from CSV, export reservations to CSV and Excel |

## How the code is organised (Clean Architecture)

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/architecture-dark.svg"><img alt="Clean Architecture layers of the hotel project" src="docs/images/architecture.svg" width="100%"></picture></p>

Think of an onion. The **centre** (Domain) holds the pure business rules and knows nothing about databases or screens. Around it the **Application** layer describes the use cases ("book a room", "record a payment") and lists what it needs from the outside as **ports** (interfaces such as `IEmailSender`). The **Infrastructure** layer plugs real tools into those ports: SQLite through EF Core, QuestPDF for PDFs, QRCoder for QR codes, ClosedXML for Excel, a log file or SMTP for email. The two screens (**Hotel.Web** and **Hotel.Wpf**) sit on the outside and only call the use cases.

The code is laid out by **kind of thing**, not by feature, so you can see the hexagon in the folders:

```
src/
├── Hotel.Domain/            the centre. Imports nothing.
│   ├── Models/              Clients · Inventory · Reservations · Staff · Reporting   (aggregates, value objects)
│   ├── Ports/               interfaces the domain needs from the outside
│   │   ├── Persistence/     repositories, report queries, unit of work, database initializer
│   │   ├── Documents/       voucher PDF, CSV and Excel writers, CSV reader
│   │   └── Platform/        clock, email sender, password hasher
│   └── Services/            pure rules: StayPricing, PasswordPolicy, EmailAddress
├── Hotel.Application/
│   └── UseCases/            one class per operation: Reservations · Clients · Inventory · Staff · Reporting
├── Hotel.Infrastructure/    the adapters. One folder per technology.
│   ├── Persistence/         EF Core: DbContext, Repositories/, Queries/, unit of work, seeding
│   ├── Email/               log file, SMTP, Resend
│   ├── Documents/           QuestPDF + QRCoder, ClosedXML, CSV
│   ├── Security/            PBKDF2 password hashing
│   ├── Time/                system clock
│   └── Composition/         AddHotel(...): the one place that plugs adapters into ports
├── Hotel.Web/               driving adapter 1: MVC front office
└── Hotel.Wpf/               driving adapter 2: WPF back office
```

**Ports and adapters, where to look.** A *port* is an interface. A *driven* (outbound) port is something the business needs done for it: `IReservationRepository`, `IEmailSender`, `IVoucherGenerator`. All of them live in `Hotel.Domain/Ports`, and each file says `PORT` above the interface. Its *adapter* is the class in `Hotel.Infrastructure` that does the real work, and says `ADAPTER for ...` above the class. A *driving* (inbound) port is how the outside asks the business to do something. Here it is the use case itself: `BookRoom.CallAsync(...)`. Those are marked `INBOUND PORT`. The two screens are the adapters that call them. Making the inbound port an explicit interface per use case would add 30 files and no new behaviour, so it is left implicit on purpose.

The rule is checked by a test (`tests/Hotel.Tests/ArchitectureTests.cs`), not just written here. More detail in [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

The rule: **arrows point inward only**. Because of that you can swap SQLite for another database, or the PDF library for another one, without touching a single business rule, and every rule can be tested without a screen or a database.

| Project | Role |
|---|---|
| `Hotel.Domain` | The aggregates (`Reservation`, `Client`, `Room`, `RoomType`, `AppUser`), their value objects (`StayPeriod`, `ReservationCode`), the rules they own, and every port |
| `Hotel.Application` | One class per use case (BookRoom, RecordPayment, RegisterClient, AddRoomType, CreateStaff, BuildDashboard, ExportReservationsCsv, ...) |
| `Hotel.Infrastructure` | The adapters: EF Core repositories and queries, PBKDF2 hashing, QuestPDF + QRCoder voucher, ClosedXML and CSV writers, CSV reader, email (log file, SMTP or Resend), and the `AddHotel(...)` composition root |
| `Hotel.Web` | MVC front office, cookie authentication, Bootstrap |
| `Hotel.Wpf` | WPF back office, MVVM, thin views |
| `Hotel.Tests` | xUnit tests on an in-memory SQLite database, plus the architecture rules |

### SOLID, in plain words

- **S (one job each):** one class per use case. Controllers and view models only translate between a screen and a use case.
- **O (extend without editing):** a new email channel is a new class behind `IEmailSender`. That is exactly how SMTP was added.
- **L and I (small, honest interfaces):** tiny ports such as `IClock` and `IPasswordHasher`, so a test double behaves like the real thing.
- **D (depend on abstractions):** Application defines the interfaces, Infrastructure implements them, and each app wires them together once at startup.

## A booking, step by step

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/booking-dark.svg"><img alt="Booking flow: customer to confirmation email and PDF voucher" src="docs/images/booking.svg" width="100%"></picture></p>

1. The customer picks dates and sees only rooms that are really free.
2. `StayPeriod` checks that no other reservation overlaps (the check-out day is free for the next guest) and `StayPricing` computes nights x price.
3. The reservation is saved in one transaction. If anything fails, nothing is saved.
4. A confirmation email is sent asynchronously, so the page does not wait for it.
5. A PDF voucher is generated with a QR code that holds the reservation code.
6. Only the owner of the reservation can download the voucher.

## Reservation status rules

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/statuses-dark.svg"><img alt="Allowed reservation status transitions" src="docs/images/statuses.svg" width="100%"></picture></p>

A reservation moves forward only: Pending, Confirmed, CheckedIn, CheckedOut. It can be cancelled only before check-in. The code refuses every other move, and a payment can never be larger than the remaining balance.

## Quality

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/images/tests-dark.svg"><img alt="Test count per milestone: 9, 11, 22, 24, 26, 32" src="docs/images/tests.svg" width="100%"></picture></p>

51 automated tests pass. They cover the rules the aggregates own (stay dates, code shape, balance, lifecycle, room prices and capacity, email and password shape), overlap rules, booking, the voucher and QR (the QR decodes to the reservation code), owner-only access, staff, catalog, payments, status rules, search/sort/paging, dashboard alerts, CSV and Excel export, CSV import and SMTP failure handling. Security basics: salted PBKDF2 password hashes, anti-forgery tokens, owner-only vouchers, and CSV export that neutralises spreadsheet formulas.

## How to run (simple steps)

1. Install the **.NET 10 SDK** (https://dotnet.microsoft.com/download). Check with `dotnet --version`.
2. Open a terminal in the project folder (the one that contains `HotelApp.slnx`). In VS Code: File, Open Folder, then Terminal, New Terminal.
3. Run the commands below, one at a time. The web app and the WPF app are separate programs: stop one (Ctrl+C) before starting the other in the same terminal, or open a second terminal.
4. Open http://localhost:5077 in a browser for the website. The WPF window opens by itself (Windows only; on Linux or macOS only the tests and the website run).

```
dotnet test                                  # 34 tests should pass
dotnet run --project src/Hotel.Web           # front office: http://localhost:5077
dotnet run --project src/Hotel.Wpf           # back office window (Windows only)
```

Demo staff login for the WPF app: `admin@hotel.local` / `Admin12345` (change it in the Employees tab). Customers register themselves on the website.

The first start creates the database and demo rooms. Data and logs:
- Web: `src/Hotel.Web/App_Data/` (`hotel.db`, `logs/emails.log`, `logs/app.log`)
- WPF: `%LocalAppData%\HotelApp\` (`hotel.db`, `emails.log`, `app.log`). Set `HOTEL_DATA_DIR` to use another folder.

The two apps use separate databases by default. To make them share one, point both to the same folder.

**Real emails (optional).** By default, confirmation emails are written to `emails.log`. To send them for real, set these environment variables before starting: `HOTEL_SMTP_HOST`, `HOTEL_SMTP_PORT` (587), `HOTEL_SMTP_USER`, `HOTEL_SMTP_PASSWORD`, `HOTEL_SMTP_FROM`, `HOTEL_SMTP_SSL` (`false` to turn off SSL). A failed send is logged and never blocks a booking.

**PostgreSQL instead of SQLite (optional).** The provider is swappable by configuration only, no code changes. The easiest demo is Docker (compose file included: PostgreSQL + Mailpit, a fake SMTP server with a web inbox):

```
docker compose up -d                     # starts PostgreSQL (localhost:5432) and Mailpit (fake SMTP)
docker compose down                      # stops the stack
```

Then start the web app against them (one line):

```
HOTEL_DB_PROVIDER=postgres HOTEL_SMTP_HOST=localhost HOTEL_SMTP_PORT=1025 HOTEL_SMTP_SSL=false dotnet run --project src/Hotel.Web
```

Mailpit catches every email the app sends: open http://localhost:8025 for the web inbox. Set `HOTEL_DB_CONNECTION` to override the default `Host=localhost;Port=5432;Database=hotel;Username=hotel;Password=hotel`.

**Resend instead of SMTP (optional).** SMTP stays the default real sender. The Resend API (https://resend.com) is available as a second adapter: set `HOTEL_EMAIL_PROVIDER=resend` and put your key in `RESEND_API_KEY` (environment variable only, never in code or files; `HOTEL_RESEND_FROM` sets the sender). Without a key, it falls back to the log file.

## Presentation

An animated slide deck about the architecture lives in [`presentation/`](presentation/): open `Hotel_ISGI_Azli_Deck.html` in any browser (works offline, arrow keys to move, F for fullscreen). A PDF copy is next to it.

## Honest notes

- The WPF windows were written and compiled on Linux, and the logic behind every button is tested, but the windows have not been opened on Windows yet. Expect small layout fixes on the first run.
- Sorting by price is not offered in lists, because SQLite cannot sort decimals in SQL.
- Clients created by staff cannot log in until they register on the website.
- The animated diagrams are generated by `docs/images/build-readme-art.py` (Python 3 only).
