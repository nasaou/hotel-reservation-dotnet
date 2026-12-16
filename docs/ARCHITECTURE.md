# Hotel ISGI Azli architecture

This page is the contract. The README is the tour.

## 1. Goals

1. **Business rules in one place.** A reservation cannot skip its lifecycle, a payment cannot exceed the balance, a stay cannot end before it starts. These rules live in `Hotel.Domain` and nowhere else.
2. **Replaceable edges.** The database, the email provider, the PDF and Excel libraries and the screens can change without a business rule changing.
3. **Testable without the edges.** Every rule runs in a test with no screen. Adapters are tested on in-memory SQLite.

## 2. Layers (arrows point inward)

| layer | contents | may reference |
|---|---|---|
| `Hotel.Domain` | `Models` (aggregates, value objects), `Ports` (interfaces), `Services` (pure rules) | nothing |
| `Hotel.Application` | `UseCases`: one class per operation | Domain |
| `Hotel.Infrastructure` | adapters for every port, and `Composition` (DI wiring) | Application, Domain |
| `Hotel.Web`, `Hotel.Wpf` | driving adapters: controllers and view models | Application, Domain, and Infrastructure only to call `AddHotel(...)` |

`ArchitectureTests` fails the build if Domain gains a reference, if Application references anything but Domain, or if Infrastructure references a screen.

## 3. Ports and adapters

```
          driving side                          driven side
  (who asks the business)                 (what the business asks for)

  Hotel.Web  ──┐                                    ┌──▶ IReservationRepository ──▶ ReservationRepository (EF Core)
               ├──▶  Use case  ──▶  Domain model ───┼──▶ IEmailSender           ──▶ File / Smtp / Resend
  Hotel.Wpf  ──┘   (BookRoom)                       ├──▶ IVoucherGenerator      ──▶ QuestPDF + QRCoder
                                                    └──▶ IClock, IPasswordHasher, IUnitOfWork ...
```

* **Driving (inbound) port**: the public method of a use case, for example `BookRoom.CallAsync`. It is implicit: the class is the port. No interface per use case, because nothing would implement it twice.
* **Driven (outbound) port**: an interface in `Hotel.Domain/Ports`, in three groups.
  * `Persistence`: repositories, `IDashboardQueries`, `IReservationReportReader`, `IUnitOfWork`, `IDatabaseInitializer`
  * `Documents`: `IVoucherGenerator`, `IReservationCsvExporter`, `IReservationExcelExporter`, `IRoomTypeCsvReader`
  * `Platform`: `IClock`, `IEmailSender`, `IPasswordHasher`
* **Adapter**: a class in `Hotel.Infrastructure` that implements a port. Each says `ADAPTER for ...` above the class. A test checks every port has one.
* **Composition root**: `Infrastructure/Composition/DependencyInjection.cs`. The one place that picks which adapter fills which port, from configuration.

Ports and adapters are both marked with a comment in the source, so a search for `PORT` or `ADAPTER` lists them.

## 4. Where a new thing goes

| you want to... | add |
|---|---|
| a new business rule | a method on the aggregate in `Domain/Models`, or a pure class in `Domain/Services` |
| a new operation | one class in `Application/UseCases/<Context>`, one line in `AddUseCases` |
| talk to something new (SMS, S3) | an interface in `Domain/Ports/...`, a class in `Infrastructure/...`, one line in `Composition` |
| swap a provider | a new adapter for the same port, and a branch in `Composition` |
| a new screen | a new project that calls the use cases and `AddHotel(...)` |

## 5. SOLID, as used here

* **S**: one use case per class. The confirmation email text is its own class, `BookingConfirmationEmail`, apart from the booking rules.
* **O**: a new email channel is a new class behind `IEmailSender`.
* **L**: `FileEmailSender`, `SmtpEmailSender` and `ResendEmailSender` are interchangeable.
* **I**: ports are small and grouped by purpose. A use case asks for the two or three it needs.
* **D**: use cases depend on `Hotel.Domain.Ports`, never on EF Core or a library.

## 6. Known trade-offs

* Aggregates keep EF Core navigation properties (`Reservation.Client`, `Reservation.Room`) and a private parameterless constructor. They carry no EF types or attributes, but the shape is chosen to suit EF. A strict version would map to separate persistence models.
* Use cases return domain objects to the screens, so the screens reference `Hotel.Domain`. Return DTOs if a screen should never see an aggregate.
* The `README.fr.md`, `README.ar.md` and `README.darija.md` translations still describe the old folder names.
