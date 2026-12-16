# Hotel ISGI Azli — project dossier and deck brief

This file has two jobs, and you should read all of it before writing any code.

1. **Tell you what this project actually is.** Sections 1 to 11 are the material: what the app does,
   the stack, the numbers, the layers, every screen, the booking flow, the data model, the security
   details, and an honest list of what is structurally wrong with the code.
2. **Tell you how to build the presentation from it.** Sections 12 to 17 are the deck spec: build rules,
   the design system, and thirteen slides with exact copy, layout, motion and a speaker note.

Everything factual below was read from the repository, not recalled: the review in section 10 is of
`master` at `c6203a6`, and the numbers in section 4 are counted after the cleanup described in the same
section. Where a slide would overstate what the code does, section 16 says so; respect it.

---

# Part 1 — The project

## 1. In one paragraph

A hotel needs two programs that share one brain: a **website for guests** to search and book rooms,
and a **desktop back office for staff** to run the hotel. Both are thin screens. The booking rules,
payments, PDF voucher, email and exports live in one shared core library, so a rule is written once
and both programs obey it. Course: **Mini-Projet DotNet 2026/27** (EMSI), group of four, C# and .NET 10.

## 2. What the app does

| For guests (website, ASP.NET Core MVC) | For staff (desktop, WPF) |
|---|---|
| Create an account and sign in | Sign in as an employee |
| Search rooms free for chosen dates and party size | Dashboard: occupancy, arrivals, departures, revenue, alerts |
| Book a room in one click | Reservations: search, filter, sort, page; check-in, check-out, cancel |
| Receive a confirmation email | Record a payment, never above the remaining balance |
| Download a PDF voucher with a QR code | Rooms and room types, put a room out of service |
| See "my reservations" | Clients and employees: add, edit, delete |
| | Import room types from CSV, export reservations to CSV and Excel |

The two programs never talk to each other directly. They share a database and a core library.

## 3. The stack

| Piece | What is used |
|---|---|
| Runtime | .NET 10 (`net10.0`; the WPF project targets `net10.0-windows`) |
| Language | C#, nullable enabled, implicit usings, file-scoped namespaces, primary constructors |
| Web | ASP.NET Core MVC with cookie authentication, Razor views, Bootstrap 5.3.3 (local copy, no CDN) |
| Desktop | WPF, MVVM, no MVVM framework (hand-written `INotifyPropertyChanged` and `ICommand`) |
| Data | EF Core 10, SQLite by default, PostgreSQL 16 by environment variable |
| PDF | QuestPDF 2025 (community licence) |
| QR | QRCoder 1.9 |
| Excel | ClosedXML 0.105 |
| Email | A log file, SMTP (System.Net.Mail), or the Resend API 0.29 |
| Passwords | PBKDF2-HMAC-SHA256, 120,000 iterations, random 16-byte salt, fixed-time compare |
| Tests | xUnit 2.9 on in-memory SQLite (see section 14: not for slides) |
| Local demo stack | `docker-compose.yml`: PostgreSQL 16 and Mailpit (fake SMTP plus a web inbox on port 8025) |

Seven NuGet packages exist in the whole solution, all of them in `Hotel.Infrastructure`.
`Hotel.Domain` and `Hotel.Application` have **zero** package references. That is the single most
useful fact in this file, and slide 4 is built on it.

## 4. The numbers

| Measure | Value |
|---|---|
| Projects in the solution | 6 (Domain, Application, Infrastructure, Web, Wpf, Tests) |
| C# files / lines | 62 files, about 2,370 lines |
| XAML files / lines | 4 files, 695 lines |
| Razor files / lines | 10 files, 141 lines (7 pages plus the layout and imports) |
| Domain | 2 files, 83 lines: 6 entities, 3 enums, 1 rules class |
| Application | 22 files, 569 lines: 8 services, 13 ports (one file each), small records for paging and filters |
| Infrastructure | 17 files, 581 lines: 6 aggregate adapters, 1 `DbContext`, 1 seeder, 1 DI entry point |
| Web | 6 C# files, 165 lines, 4 controllers, 12 actions, 7 pages |
| WPF | 11 C# files, 511 lines, 6 view models, 3 windows |
| Ports (interfaces) in Application | 13: twelve ports plus `IDatabaseInitializer` |
| Controller actions | 12 |
| Database tables | 6 |
| Seed data on first run | 1 admin, 3 room types (60 / 95 / 170 per night), 9 rooms |
| Environment variables | 12 (see section 6) |
| NuGet packages | 7, all in Infrastructure |
| Automated tests | 34 (section 16: keep off the slides) |

## 5. Data model

Six tables, all `int` identity keys, no migrations (the schema is created with `EnsureCreated`).

- **AppUser** — back-office staff. `Email` (unique), `FullName`, `PasswordHash`, `Role` (Admin, Employee).
- **Client** — a guest account. `Email` (unique), `FullName`, `Phone`, `PasswordHash`.
- **RoomType** — `Name`, `Description`, `PricePerNight` (decimal 10,2), `Capacity`, `ImagePath`.
- **Room** — `Number` (unique), `RoomTypeId`, `IsActive`. A room belongs to one type.
- **Reservation** — `Code` (unique, `HB-` plus 8 hex characters), `ClientId`, `RoomId`, `CheckIn`,
  `CheckOut` (exclusive), `TotalPrice`, `Status`, `CreatedAtUtc`, and `Payments`. `Nights` is computed,
  not stored.
- **Payment** — `ReservationId`, `Amount`, `Method` (Cash, Card, Transfer), `PaidAtUtc`.

Enums: `UserRole { Admin, Employee }`, `ReservationStatus { Pending, Confirmed, CheckedIn, CheckedOut, Cancelled }`,
`PaymentMethod { Cash, Card, Transfer }`.

Rules that the code enforces:

- Check-out is exclusive, so back-to-back stays do not overlap: `checkIn < otherCheckOut && otherCheckIn < checkOut`.
- Price is `nights x price per night` for the room's type.
- Check-in cannot be in the past.
- A reservation moves forward only: Pending or Confirmed to CheckedIn, CheckedIn to CheckedOut,
  Pending or Confirmed to Cancelled, Pending to Confirmed. Everything else is refused.
- A payment cannot exceed the remaining balance, and cannot be added to a cancelled reservation.
- A client with reservations cannot be deleted.
- The last administrator cannot be deleted.

## 6. Architecture and layers

Six projects, and the compile-time references are the architecture:

```
Hotel.Domain          no references, no packages
Hotel.Application     -> Domain                no packages
Hotel.Infrastructure  -> Application           EF Core, QuestPDF, QRCoder, ClosedXML, Resend
Hotel.Web             -> Infrastructure        ASP.NET Core MVC (front office)
Hotel.Wpf             -> Infrastructure        WPF (back office)
Hotel.Tests           -> Domain, Application, Infrastructure
```

- **Domain** holds the entities and `StayRules` (overlap, nights, price). Nothing else. It knows no
  database, no screen, no framework.
- **Application** holds the use cases as services, and declares the **ports** the use cases need
  (`IEmailSender`, `IRoomRepository`, `IClock`, `IVoucherGenerator`, and nine more), one file per port,
  grouped by aggregate. It never names a concrete technology.
- **Infrastructure** implements the ports: EF Core repositories, the SQLite or PostgreSQL `DbContext`,
  PBKDF2 hashing, QuestPDF voucher, QRCoder QR, ClosedXML Excel, the three email senders, the seeder,
  and one extension method `AddHotel(...)` that wires everything.
- **Web** and **Wpf** are the two screens. Controllers and view models translate between a screen and
  a use case, and hold no business rules.

The eight services in Application, one per business area: `BookingService`, `ClientAccountService`,
`StaffService`, `ClientAdminService`, `CatalogService`, `ReservationAdminService`, `DashboardService`,
`DataExchangeService`.

**How wiring happens:** one call, `services.AddHotel(sqlitePath, emailLogPath)`, registers the
`DbContext`, one adapter per port and the 8 services. Web calls it in `Program.cs`, WPF calls it in
`App.xaml.cs`. Configuration is entirely environment variables, so nothing is compiled in:

| Variable | Effect |
|---|---|
| `HOTEL_DB_PROVIDER=postgres` | switch from SQLite to PostgreSQL |
| `HOTEL_DB_CONNECTION` | PostgreSQL connection string |
| `HOTEL_EMAIL_PROVIDER=file\|smtp\|resend` | pick the email adapter |
| `HOTEL_SMTP_HOST`, `_PORT`, `_USER`, `_PASSWORD`, `_FROM`, `_SSL` | SMTP settings |
| `RESEND_API_KEY`, `HOTEL_RESEND_FROM` | Resend settings |
| `HOTEL_DATA_DIR` | where the WPF app keeps its SQLite file and logs |

## 7. Every screen

### Website (7 pages, 4 controllers, 12 actions)

1. **Home** (`GET /`) — a headline, a search card with check-in, check-out and guests (dates default to
   tomorrow and plus three days, check-out can never precede check-in; a few lines of JavaScript keep
   the two date inputs consistent), and three perks. Submitting goes to the rooms page as a GET.
2. **Available rooms** (`GET /Rooms`) — a summary strip (dates, nights, guests, "change dates"), then one
   card per free room: type name, room number, description, capacity, price per night, and the total for
   the stay, with a "Book this room" button. An empty state says no rooms for these dates. Only rooms
   that are active, big enough, of the right type and not already booked appear.
3. **Register** (`GET/POST /Account/Register`) — email, full name, phone, password. Signs the guest in
   immediately after creating the account.
4. **Sign in** (`GET/POST /Account/Login`) — email and password, with a safe return URL.
5. **Confirmation** (`GET /Booking/Confirmation/{id}`) — the reservation code, room, dates, nights, total
   and status, plus the link to the voucher. Refuses to show a reservation that is not the signed-in
   guest's.
6. **My bookings** (`GET /Booking/Mine`) — the guest's reservations, newest first.
7. **Error** (`/Home/Error`) — the generic failure page.

Non-page endpoints: `POST /Booking/Create` (books and redirects), `GET /Booking/Voucher/{id}` (streams
the PDF), `POST /Account/Logout`.

### Back office (WPF: 1 login window, 1 main window with 5 tabs, 1 dialog)

1. **Sign-in window** — email and password; the password box hands its value over, it is never stored in
   a view model.
2. **Dashboard** — stat cards: active rooms, occupied tonight with an occupancy percentage, arrivals
   today, departures today, revenue over the last 30 days, and a count per status. Below them, alerts:
   an arrival in the next two days with nothing paid, a guest who should have checked out, rooms out of
   service.
3. **Reservations** — a search box, a status filter, a sort choice (check-in, code, client, status) and a
   descending toggle, fifteen rows per page with paging. Row actions: check in, check out, cancel.
   A payment box takes an amount and a method. Export the current filter to CSV or Excel.
4. **Rooms** — the room types (name, price, capacity) with a form to add one, the rooms with a type and an
   active flag, a form to add a room, a toggle to take a room out of service, and a CSV import for room
   types.
5. **Clients** — search, add, edit, delete; a client with reservations is refused.
6. **Employees** — search, add with a role, delete; the last administrator is refused.

Every button runs in its own dependency-injection scope, so each click gets a fresh `DbContext`, and
rejections are shown in a dialog instead of crashing the window.

## 8. A booking, end to end

1. The guest submits dates and party size. `RoomsController` asks `BookingService.FindAvailableRoomsAsync`,
   which asks the repository which room ids are busy in that window, then asks for active rooms of the
   right capacity that are not in that set.
2. The guest clicks book. `POST /Booking/Create` calls `BookingService.BookAsync` with the signed-in
   client id.
3. `BookAsync` rejects a past check-in, loads the client and the room, recomputes availability for the
   window and refuses if the room is gone, then prices the stay with `StayRules.Price`.
4. It creates the reservation with a `HB-` code, status Confirmed, and saves once (`SaveChanges`). The
   commit is atomic: a half-written reservation cannot exist.
5. After the commit it builds the confirmation email and a PDF voucher whose QR encodes `HOTEL-ISGI-AZLI|<code>`,
   then hands both to `IEmailSender`. The SMTP and Resend adapters log a failure instead of failing the
   booking.
6. The guest lands on the confirmation page. The voucher endpoint re-checks that the reservation belongs
   to the signed-in client before streaming the PDF.

## 9. Security and data handling

- Passwords: PBKDF2-HMAC-SHA256, 120,000 iterations, random salt per password, stored as
  `iterations.salt.hash`, verified in fixed time. No plaintext anywhere.
- Every POST form carries an anti-forgery token (`ValidateAntiForgeryToken`).
- Vouchers and confirmations are owner-only: the client id in the cookie is compared to the reservation's.
- Cookie authentication, 8-hour expiry, safe local return URLs only.
- CSV export prefixes a value starting with `=`, `+`, `-` or `@` with an apostrophe, so a client name
  cannot become a spreadsheet formula.
- Unique indexes on user email, client email, room number and reservation code.
- Logging: the web app writes to `App_Data/logs/app.log` through a small custom provider; the WPF app
  writes to `app.log`; every email is also appended to `emails.log` even when a real provider sends it.
- The seeded demo admin (`admin@hotel.local`) exists for the demo only and the code says so.

## 10. What was structurally wrong, and what changed

He asked for the structure to be tidied, not just reported. This is the review, in the order it was
worked in, least risk first, with the state of each item after the `structure/cleanup` branch.

**FIXED 1. The two screens compiled against Infrastructure, not Application.**
`Hotel.Web.csproj` and `Hotel.Wpf.csproj` referenced only `Hotel.Infrastructure`. `using Hotel.Application`
compiled by transitive reference, so the project graph said "screens depend on the database" while the
code pretended otherwise. `Program.cs` (15-17) and `App.xaml.cs` (35-37) even resolved `HotelDbContext`
and called the static `DbSeeder`.
Now: both projects reference Application and Domain directly, transitive project references are switched
off in both csproj files, and schema creation plus demo data go through the `IDatabaseInitializer` port,
so neither screen project names a `DbContext` or the seeder any more.

**FIXED 2. Six ports for three tables, in two naming families, in three arbitrary files.**
`IRoomRepository` and `IRoomCatalog` both wrapped `db.Rooms`; same for `IReservationRepository` vs
`IReservationQueries` and `IClientRepository` vs `IClientQueries`. `IUserRepository` had no twin, so the
pattern was not even consistent, and callers picked arbitrarily.
Now: one port per aggregate (`IRoomRepository`, `IReservationRepository`, `IClientRepository`,
`IUserRepository`, `IRoomTypeRepository`, `IPaymentRepository`), one adapter per table, one file per port
under `Application/Abstractions`.

**FIXED 3. The overlap rule existed four times, and the tested copy never ran.**
`StayRules.Overlaps` was called only from tests. At runtime the rule was raw SQL in two repositories and
a third variant in the dashboard.
Now: the predicate is written once, in `ReservationRepository.Overlapping()`, and both availability
queries call it. A test walks a matrix of windows and asserts that predicate and `StayRules.Overlaps`
agree, so they cannot drift apart again. EF cannot translate the domain method into SQL, so the test is
what holds the two together.

**FIXED 4. "Last admin" was counted with a paged search.**
`StaffService` called `users.SearchAsync(null, 1, 1000)` and counted the page: silently wrong past a
thousand users, and it loaded every user to count them.
Now: `IUserRepository.CountAdminsAsync`, counted in SQL.

**FIXED 5. A port whose only consumer lived in Infrastructure.**
`IQrCodeGenerator` had one implementation and was used only by `QuestPdfVoucherGenerator`, also in
Infrastructure: an Application port nobody in Application called.
Now: `QrCoderGenerator` is a plain class in Infrastructure, next to its only consumer.

**OPEN 6. Money math sits on a service, not the entity, and depends on what the query happened to load.**
`ReservationAdminService.Paid` and `Balance` are static and read `r.Payments`. They are called from the
dashboard, the CSV export, the Excel exporter in Infrastructure and the WPF view model. Any query that
forgets `Include(Payments)` silently reports 0 paid and a full balance, with no error.
Next pass: a paid total on the reservation, projected by the query.

**OPEN 7. Check-then-book is not atomic, and the notification lives inside the booking use case.**
`BookAsync` checks availability then saves: two concurrent bookings of the same room can both pass. It
also sends the email in the same method, after the commit, so if that adapter throws, the controller tells
the guest the booking failed while the reservation is already saved, and their retry duplicates it.
Next pass: a transaction around check-and-book, and the notification moved behind an outbox.

**OPEN 8. The WPF layer is a service locator, not MVVM wiring.**
Every command does `sp.GetRequiredService<X>()` inside `IScopeRunner`, so a view model's real
dependencies are invisible and it cannot be tested without the whole container. `App.Services` is a
static container.
Next pass: inject the service into the view model and let the runner own the scope.

Smaller, still open, one line each:

- `IUnitOfWork` is one method wrapping `SaveChanges`, so every use case must remember the call and mutate
  tracked entities. `IReservationExcelExporter` is one method, one implementation, one caller.
- SQLite's limits leaked into the application's contract: price sorting is not offered and payments are
  filtered in memory "because SQLite".
- Email and password validation is copy-pasted in three services, and `ClientAdminService` mentions a
  "forgot password" flow that does not exist.
- `RoomsController` uses `DateTime.Today` while everything else goes through `IClock`.
- Resend's own `EmailAttachment` type collides with the application DTO, so `Resend.cs` is full of
  fully-qualified names.
- Result records are scattered: `PagedResult` in `Paging.cs`, `DashboardStats` and `Alert` inside
  `DashboardService.cs`, `ImportResult` inside `DataExchangeService.cs`.

## 11. What is genuinely right

Say this plainly in the viva, because it is true and it is the hard part:

- `Hotel.Domain` and `Hotel.Application` have zero package references between them. Nothing in the core
  can reach a database, a PDF library or a web framework, because it is not on the dependency graph.
- The dependency direction inside the solution is correct: Application depends on Domain, Infrastructure
  depends on Application, and nothing depends on Infrastructure except the two hosts and the tests.
- One wiring point (`AddHotel`) and environment-only configuration. The database and the email channel
  really do swap without touching a service, a controller or a view.
- Two programs, one core, no duplicated rule: the website and the desktop app call the same eight services.
- After the cleanup: one adapter per table, one port per aggregate, one overlap predicate, and screens
  that cannot reach the database even by accident, because the reference is not in their csproj graph.

---

# Part 2 — The deck

## 12. Build rules

- One file: `Hotel_ISGI_Azli_Deck.html`. No build step, no bundler, no npm.
- Inline all CSS in a `<style>` block. No CDN links, no Google Fonts, no external images: it must open
  from a USB stick with no internet.
- 16:9 stage, fixed 1280x720 design size, scaled to fit the window with `transform: scale()` so text
  never reflows mid-animation.
- Navigation: arrow keys, space, click the right half to advance and the left half to go back, a thin
  progress bar at the bottom, a slide counter `3 / 13` in a corner.
- Print to PDF must work: `@media print` puts one slide per landscape page, animations off, everything at
  its final state. The PDF is a backup; the HTML is the deck.
- Motion: one entrance per slide, staggered children, 400-600 ms, `ease-out`. Nothing loops, nothing
  bounces, nothing parallaxes. If an animation delays reading a line by more than a second, cut it.
- Visible keyboard focus, `prefers-reduced-motion` respected.

## 13. Design system

Warm paper, deep teal ink, serif headlines. Quiet and documentary, not "startup gradient". This is the
identity of the deck it replaces, keep it.

```
--ink        #251f21   headlines, body on light
--ink-soft   #585254   secondary text, captions
--teal       #1f6e5d   primary accent: rules, kickers, active states
--teal-mid   #2f8f7a   hover, secondary accent
--mint       #d8eee7   tinted panels
--mint-line  #9ec9bc   borders on tinted panels
--paper      #f7f3f1   slide background
--line       #e0dcda   hairlines, table borders
--red        #c8232f   one warning accent only
--amber      #9a6700   second accent, sparingly
--purple     #8a5aa0   third accent, only on the SOLID slide
```

- **Type:** `Georgia, serif` for headlines and slide numbers, `Arial, Helvetica, sans-serif` for body,
  `Consolas, monospace` for code and file names.
- **Headline:** 44-54 px, leading 1.05, never more than nine words.
- **Kicker:** 12 px, uppercase, 0.14em letter-spacing, teal, above the headline.
- **Body:** 18-20 px, at most 62 characters per line. Bullets are sentences, not noun phrases.
- **Layout:** 96 px side margins, a 12-column grid, headline in the same position on every slide so the
  deck does not jump.
- **Rules over boxes.** Separate with 1 px hairlines, not drop shadows. No card shadows, no
  rounded-everything, no icon fonts, no emoji.
- **One idea per slide, one focal element.** Where a slide has a diagram, the words around it are captions.

**The recurring motif.** A port-and-adapter diagram: a solid inner box (Domain, Application) and outer
boxes (Infrastructure, screens) joined by short lines that stop at the boundary and end in a small open
circle, the port. Reuse it on slides 3, 5, 6 and 7 so the audience learns to read it once.

## 14. The thirteen slides

Each slide gives the exact headline, the copy to use, the visual, the motion, and a speaker note to say
out loud (30-45 seconds, never printed on the slide).

### Slide 1 — Title

- Kicker: `MINI-PROJET DOTNET 2026/27`
- Headline: **Hotel ISGI Azli**
- Sub: `Clean architecture, proven by a working hotel.`
- Three lines under it, each with a teal tick: `Two apps, one core` / `Every adapter swaps` / `Change is cheap`
- Footer: `[TEAM MEMBERS] · C# · .NET 10 · Entity Framework Core · WPF · ASP.NET Core MVC`
- Visual: a thin teal hairline under the headline and a faint watermark of a building outline. Nothing else.
- Motion: headline fades up 12 px, the three lines stagger 120 ms apart.
- Note: name the project in one sentence, then the promise: two programs, one shared core, and the core
  is what this presentation is about.

### Slide 2 — The project

- Kicker: `THE PROJECT`
- Headline: **One hotel, two programs, one brain**
- Left column, `For guests: the website` / `ASP.NET Core MVC`: Search rooms for real dates / Book in one
  click / Confirmation email in seconds / PDF voucher with a QR code / My bookings, always current.
- Right column, `For staff: the desktop app` / `WPF with MVVM`: Dashboard: occupancy, revenue, alerts /
  Check-in, check-out, payments / Rooms, clients, employees / CSV import, Excel export.
- Closing line on a mint band, full width: **Both are thin screens. Every rule lives in one shared library.**
- Motion: left column slides in from the left, right column from the right, the band fades last.
- Note: two different UIs, two different lifetimes, and they must not disagree about a price or a status.

### Slide 3 — The architecture

- Kicker: `CLEAN ARCHITECTURE`
- Headline: **Dependencies point inward**
- Four concentric boxes, outside in, using the motif:
  - `PRESENTATION` — `Hotel.Web (MVC)` and `Hotel.Wpf (MVVM)` — thin screens, no business rules
  - `APPLICATION` — `BookingService, StaffService, CatalogService...` — the use cases and the ports
  - `DOMAIN` — `Client, Room, Reservation, Payment + StayRules` — depends on nothing
  - `INFRASTRUCTURE` — `EF Core, QuestPDF, QRCoder, ClosedXML, SMTP, Resend` — implements the ports
- Arrows point inward only, labelled `compile-time references`.
- Closing line: **The core never knows what surrounds it.**
- Motion: boxes draw in from the outside in, 150 ms apart, arrows last.
- Note: the arrow direction is the whole discipline; everything else in this deck follows from it.

### Slide 4 — What it buys

- Kicker: `WHAT CLEAN ARCHITECTURE BUYS`
- Headline: **Four freedoms, one design**
- 2x2 grid, each item a claim plus one line of proof:
  1. **Swap the UI.** MVC today, anything tomorrow. The core does not notice.
  2. **Swap the database.** SQLite to PostgreSQL by environment variable. No service, controller or view changes.
  3. **Swap any service.** Email, PDF, QR, Excel: each hides behind a small interface.
  4. **The core has no framework.** `Hotel.Application` has zero package references. Only the domain types it needs.
- Closing: **The next four slides show each promise kept in this project.**
- Motion: items fade up in reading order.
- Note: do not say "clean code is important". Say what it bought, concretely, then prove it.

### Slide 5 — Proof 1: UI independence

- Kicker: `PROOF 1 · UI INDEPENDENCE`
- Headline: **Two faces, one core**
- Three columns: `Hotel.Web` (the website guests see) / `Hotel.Wpf` (the desktop staff use) / `One shared core`
  (`BookingService · StaffService · CatalogService · StayRules`), with the core box visually heavier.
- Under them: **A booking rule changes in one place, and both apps follow.**
- Second line: **Contracts between layers also split the work: one teammate builds web, another WPF, in parallel.**
- Motion: the two outer columns arrive, then the core box grows from the middle to full weight.
- Note: this slide answers "why not two projects with copy-pasted logic".

### Slide 6 — Proof 2: swappable services

- Kicker: `PROOF 2 · SWAPPABLE SERVICES`
- Headline: **One port, three email adapters**
- Left, the real interface, monospace 15 px, syntax lightly coloured:

```csharp
// the port, owned by Application
public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body,
        CancellationToken ct = default,
        IReadOnlyList<EmailAttachment>? attachments = null);
}
```

- Right, the three adapters as three rows:

```
HOTEL_EMAIL_PROVIDER=file    -> FileEmailSender     emails land in a log; the demo needs no mail server
HOTEL_EMAIL_PROVIDER=smtp    -> SmtpEmailSender     Mailpit in Docker catches every message
HOTEL_EMAIL_PROVIDER=resend  -> ResendEmailSender   real API delivery, key from the environment only
```

- Closing: **Resend was added in one new file. BookingService and both UIs: untouched.**
- Motion: code block fades, rows slide in from the right, the closing line underlines itself.
- Note: the interface is five lines. That is the point: the smaller the port, the cheaper the swap.

### Slide 7 — Proof 3: database independence

- Kicker: `PROOF 3 · DATABASE INDEPENDENCE`
- Headline: **SQLite to PostgreSQL: one environment variable**
- Left, a terminal block:

```
HOTEL_DB_PROVIDER=postgres
HOTEL_DB_CONNECTION=Host=localhost;Database=hotel;Username=hotel;...

docker compose up -d
dotnet run --project src/Hotel.Web
```

- Right, three single-line claims: `Same DbContext. Same queries. Same services.` /
  `The provider choice lives entirely in Infrastructure.` / `We ran the full app on PostgreSQL and watched the confirmation email land in Mailpit.`
- Motion: the terminal block types its first two lines only (40 ms per character, then stop and fade the
  rest in). No fake typing anywhere else in the deck.
- Note: SQLite for the demo because it is one file and needs no server; PostgreSQL because that is what a
  real hotel would run. Same code.

### Slide 8 — SOLID

- Kicker: `SOLID, IN ONE SLIDE`
- Headline: **Five rules the code actually follows**
- Five rows, a large serif letter on the left in purple, the rule name, then the evidence from this codebase:
  - **S** Single responsibility — each adapter does one job; an SMTP failure is logged, not thrown.
  - **O** Open / closed — the Resend adapter was added without touching the booking code.
  - **L** Liskov substitution — any `IEmailSender` works wherever another one did.
  - **I** Interface segregation — ports stay small: `SendAsync`, `GeneratePdf`, `UtcNow`.
  - **D** Dependency inversion — screens depend on interfaces, never on `SmtpClient` or `DbContext`.
- Motion: rows reveal top to bottom, 80 ms apart, the letter glyph first.
- Note: one sentence per letter, no theory. The evidence column is the argument.

### Slide 9 — The booking flow

- Kicker: `THE BOOKING FLOW`
- Headline: **Search to voucher in six steps**
- Six numbered steps in a horizontal chain with hairlines between them:
  1. **Search** — dates and party size in, only free rooms out.
  2. **Book** — one click creates the reservation.
  3. **Check** — overlap and price are computed before anything is saved.
  4. **Commit** — one `SaveChanges`, so a half-written reservation cannot exist.
  5. **Notify** — the confirmation email and the PDF voucher go out after the commit; the SMTP adapter logs a failure instead of failing the booking.
  6. **Owned** — only the guest who booked can download the voucher.
- Motion: the chain draws left to right, 100 ms per step; step 4 pulses once as it lands.
- Note: steps 3 and 4 are the ones that matter: the rule runs before the write, and the write is atomic.

### Slide 10 — The website

- Kicker: `THE WEBSITE, LIVE`
- Headline: **Search, pick, book**
- Two screenshots side by side, captions `Home: pick dates, search.` and `Rooms: real prices, one click to book.`
- Motion: images fade up, captions 100 ms later.
- Note: point at the price and the dates; the availability is a real query against real reservations.

### Slide 11 — The voucher

- Kicker: `PROOF OF BOOKING`
- Headline: **A voucher the reception can scan**
- Three images with captions: the confirmation page, the generated PDF voucher, and a close crop of the QR.
- One line under them: **The QR decodes to the reservation code. Only the guest who booked can download the PDF.**
- Motion: images stagger in; the QR crop settles with one 1.05 scale.
- Note: the PDF and the QR are adapters too, QuestPDF and QRCoder, behind two small interfaces.

### Slide 12 — The back office

- Kicker: `THE BACK OFFICE`
- Headline: **Everything staff need, one window**
- Six short lines, WPF screenshot on the right:
  - **Dashboard** — occupancy, today's arrivals, revenue, alerts.
  - **Reservations** — search, filter, sort, pages; check-in, check-out, cancel.
  - **Payments** — a payment can never exceed the balance.
  - **Catalog** — rooms and room types, out-of-service flag.
  - **People** — clients and employees.
  - **Data** — CSV import, CSV and Excel export.
- Caption under the screenshot: `MVVM: one dependency-injection scope per click.`
- Motion: list items stagger; the screenshot fades in behind a hairline frame.
- Note: same services as the website, different skin; the status rules refuse illegal moves on both sides.

### Slide 13 — Close

- Kicker: `IN ONE LINE`
- Headline: **Change is cheap. That is the whole point of the architecture.**
- Three columns echoing slide 1: `Two apps, one core` — a rule changes once, both apps follow. /
  `Adapters swap by config` — database, email, PDF, QR, Excel. / `Built in parallel` — contracts between layers split the work.
- Sign-off: `Thank you.` then `[TEAM MEMBERS] · Mini-Projet DotNet 2026/27`
- Motion: headline first, columns stagger, sign-off last. Nothing else moves.
- Note: close on the cost of change, not on a feature list.

## 15. Screens to capture

From the running app, not from an old mock. 1440x900 browser window, no browser chrome, light mode, no
dev tools, no cursor. Real seeded data: at least 3 room types, 9 rooms, 4 reservations.

1. Home page with dates filled in and the search button visible.
2. Rooms results with prices and the book button.
3. Confirmation page right after a booking.
4. The PDF voucher, opened, QR visible.
5. A tight crop of the QR from that voucher.
6. WPF dashboard with the stat cards and at least one alert.
7. WPF reservations tab with rows and the payment box.

PNG, under 300 KB each, embedded as base64 data URIs so the HTML stays one file.

## 16. Facts you may state, and words to avoid

**True and safe:** .NET 10 / EF Core 10 / ASP.NET Core MVC with cookie authentication / WPF with MVVM /
SQLite by default, PostgreSQL by environment variable / QuestPDF for the voucher / QRCoder for the QR /
ClosedXML for Excel / PBKDF2 password hashing / CSV export that neutralises spreadsheet formulas / a core
library with no package references at all / 13 small ports / one adapter per table / 8 services / 6 projects /
12 controller actions / 7 website pages / 5 back-office tabs.

**Keep off the slides:** automated tests, test counts, coverage, lines of code, "AI-generated", awards,
benchmarks, or any number you cannot point at on screen. The code has 34 tests and they are real, but he
does not want the presentation to argue from tests.

**Do not overstate:** the database swap needed no changes in services, controllers or views (not "no code
changes at all": Infrastructure has provider-aware code). The commit is atomic, the email comes after it
(not "all or nothing" for the whole booking). The core is framework-free because it has no package
references, not because it is tested without a database.

**Never write on a slide:** "seamless", "robust", "cutting-edge", "leverage", "empower", "delve",
"in today's fast-paced world", exclamation marks, emoji, or a bullet that is a single abstract noun.

## 17. Fill before presenting

- `[TEAM MEMBERS]` on slides 1 and 13: four names, in the group's order.
- Slide 12 screenshot must come from Windows. With no Windows machine, use the dashboard screenshot from
  the last UX pass and say so out loud.
- Confirm 13 slides, and a PDF export of exactly 13 landscape pages with no clipped text.
