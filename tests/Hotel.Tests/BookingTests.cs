using Hotel.Application.UseCases.Clients;
using Hotel.Application.UseCases.Reservations;
using Hotel.Domain.Models.Clients;
using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Ports.Platform;
using Hotel.Domain.Services;
using Hotel.Domain;
using Hotel.Infrastructure.Documents;
using Hotel.Infrastructure.Persistence.Repositories;
using Hotel.Infrastructure.Persistence;
using Hotel.Infrastructure.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class FakeClock : IClock { public DateTime UtcNow { get; set; } = new(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc); }
public class FakeEmail : IEmailSender
{
    public List<(string To, string Subject)> Sent = new();
    public List<(string Body, IReadOnlyList<EmailAttachment>? Files)> Details = new();
    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default,
        IReadOnlyList<EmailAttachment>? attachments = null)
    { Sent.Add((to, subject)); Details.Add((body, attachments)); return Task.CompletedTask; }
}

public class BookingTests : IDisposable
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:");
    private readonly HotelDbContext _db;
    private readonly FindAvailableRooms _find;
    private readonly BookRoom _book;
    private readonly CancelReservation _cancel;
    private readonly GetReservationForClient _owned;
    private readonly GetReservationVoucher _voucher;
    private readonly FakeEmail _email = new();
    private static DateOnly D(int days) => new DateOnly(2026, 12, 5).AddDays(days);
    private static StayPeriod P(int inDays, int outDays) => StayPeriod.Create(D(inDays), D(outDays));

    public BookingTests()
    {
        _conn.Open();
        _db = new HotelDbContext(new DbContextOptionsBuilder<HotelDbContext>().UseSqlite(_conn).Options);
        _db.Database.EnsureCreated();
        var t = RoomType.Create("Double", "", 100m, 2);
        _db.RoomTypes.Add(t);
        _db.SaveChanges();                       // the room needs the type id
        _db.Rooms.Add(Room.Create("101", t.Id));
        _db.Clients.Add(Client.Register("a@b.c", "A", "", "not-a-real-hash"));
        _db.SaveChanges();

        var rooms = new RoomRepository(_db);
        var reservations = new ReservationRepository(_db);
        var uow = new EfUnitOfWork(_db);
        var vouchers = new QuestPdfVoucherGenerator(new QrCoderGenerator());
        _find = new FindAvailableRooms(reservations, rooms);
        _book = new BookRoom(reservations, rooms, new ClientRepository(_db), uow, new FakeClock(), _email, vouchers);
        _cancel = new CancelReservation(reservations, uow);
        _owned = new GetReservationForClient(reservations);
        _voucher = new GetReservationVoucher(_owned, vouchers);
    }

    [Fact] public async Task Book_computes_total_sends_email_and_blocks_double_booking()
    {
        var r = await _book.CallAsync(1, 1, P(2, 5));
        Assert.Equal(300m, r.TotalPrice);
        Assert.Equal(ReservationStatus.Confirmed, r.Status);
        Assert.Single(_email.Sent);
        await Assert.ThrowsAsync<ReservationRuleViolation>(() => _book.CallAsync(1, 1, P(4, 6)));
    }

    [Fact] public async Task Confirmation_email_has_details_and_pdf_voucher()
    {
        var r = await _book.CallAsync(1, 1, P(2, 5));
        var (body, files) = Assert.Single(_email.Details);
        Assert.Contains("Hello A", body);
        Assert.Contains(r.Code.Value, body);
        Assert.Contains("Room: 101 (Double)", body);
        Assert.Contains("Nights: 3", body);
        Assert.Contains("Total: 300.00", body);
        var pdf = Assert.Single(files!);
        Assert.Equal($"voucher-{r.Code.Value}.pdf", pdf.FileName);
        Assert.Equal("application/pdf", pdf.ContentType);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf.Content, 0, 4));
    }

    [Fact] public async Task Back_to_back_stays_are_allowed()
    {
        await _book.CallAsync(1, 1, P(2, 5));
        Assert.Equal(200m, (await _book.CallAsync(1, 1, P(5, 7))).TotalPrice);
    }

    [Fact] public async Task Cancel_frees_the_room()
    {
        var r = await _book.CallAsync(1, 1, P(2, 5));
        await _cancel.CallAsync(r.Id);
        Assert.Single(await _find.CallAsync(P(2, 5)));
    }

    [Fact] public async Task Validation_rules()
    {
        Assert.Empty(await _find.CallAsync(P(2, 5), guests: 3));
        Assert.Throws<InvalidBookingRequest>(() => StayPeriod.Create(D(5), D(2)));
        await Assert.ThrowsAsync<InvalidBookingRequest>(() => _book.CallAsync(1, 1, P(-1, 1)));
        await Assert.ThrowsAsync<InvalidBookingRequest>(() => _book.CallAsync(99, 1, P(1, 2)));
    }

    [Fact] public async Task Voucher_pdf_only_for_owner()
    {
        var r = await _book.CallAsync(1, 1, P(2, 5));
        var pdf = await _voucher.CallAsync(r.Id, 1);
        Assert.NotNull(pdf);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf!, 0, 4));
        Assert.Null(await _voucher.CallAsync(r.Id, 2));
        Assert.Null(await _owned.CallAsync(r.Id, 2));
    }

    [Fact] public void Qr_is_a_png()
    {
        var png = new QrCoderGenerator().GeneratePng("HB-TEST");
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png[..4]);
    }

    public void Dispose() { _db.Dispose(); _conn.Dispose(); }
}

/// <summary>The rules the aggregate now owns, tested without a database or a screen.</summary>
public class ReservationDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);
    private static DateOnly D(int days) => new DateOnly(2026, 12, 5).AddDays(days);
    private static StayPeriod P(int inDays, int outDays) => StayPeriod.Create(D(inDays), D(outDays));

    [Fact] public void Back_to_back_is_not_overlap() => Assert.False(P(1, 3).Overlaps(P(3, 5)));
    [Fact] public void Inside_is_overlap() => Assert.True(P(1, 5).Overlaps(P(2, 3)));
    [Fact] public void Same_dates_overlap() => Assert.True(P(1, 3).Overlaps(P(1, 3)));

    [Fact] public void A_stay_must_end_after_it_starts()
    {
        Assert.Throws<InvalidBookingRequest>(() => StayPeriod.Create(D(3), D(3)));
        Assert.Throws<InvalidBookingRequest>(() => StayPeriod.Create(D(5), D(3)));
        Assert.Equal(3, P(2, 5).Nights);
    }

    [Fact] public void Price_is_nights_times_the_rate()
    {
        Assert.Equal(300m, StayPricing.PriceFor(100m, P(2, 5)));
        Assert.Equal(50.50m, StayPricing.PriceFor(25.25m, P(2, 4)));
        Assert.Throws<InvalidBookingRequest>(() => StayPricing.PriceFor(-1m, P(2, 4)));
    }

    [Fact] public void Codes_have_one_shape()
    {
        var code = ReservationCode.New();
        Assert.True(ReservationCode.LooksValid(code.Value));
        Assert.Equal(code, ReservationCode.From(code.Value));
        Assert.Throws<InvalidBookingRequest>(() => ReservationCode.From("nope"));
        Assert.Throws<InvalidBookingRequest>(() => ReservationCode.From("HB-123"));
        Assert.Throws<InvalidBookingRequest>(() => ReservationCode.From("HB-1234ABCDE"));
    }

    [Fact] public void A_booking_starts_pending_and_priced()
    {
        var r = Reservation.Book(1, 1, P(2, 5), 100m, Now);
        Assert.Equal(ReservationStatus.Pending, r.Status);
        Assert.Equal(300m, r.TotalPrice);
        Assert.Equal(300m, r.Balance);
        Assert.Equal(0m, r.AmountPaid);
    }

    [Fact] public void Money_never_exceeds_the_balance()
    {
        var r = Reservation.Book(1, 1, P(2, 5), 100m, Now);
        r.Confirm();
        r.AddPayment(150m, PaymentMethod.Cash, Now);
        Assert.Throws<ReservationRuleViolation>(() => r.AddPayment(160m, PaymentMethod.Card, Now));
        r.AddPayment(150m, PaymentMethod.Card, Now);
        Assert.Equal(0m, r.Balance);
        Assert.Throws<InvalidBookingRequest>(() => r.AddPayment(0m, PaymentMethod.Cash, Now));
        Assert.Throws<InvalidBookingRequest>(() => r.AddPayment(-5m, PaymentMethod.Cash, Now));
    }

    [Fact] public void The_lifecycle_only_moves_forward()
    {
        var r = Reservation.Book(1, 1, P(2, 5), 100m, Now);
        Assert.Throws<ReservationRuleViolation>(() => r.MarkCheckedOut());          // not checked in yet
        r.Confirm();
        r.MarkCheckedIn();
        Assert.Throws<ReservationRuleViolation>(() => r.Cancel());            // a stay that started is not cancelled
        r.MarkCheckedOut();
        Assert.Throws<ReservationRuleViolation>(() => r.MarkCheckedIn());      // and it never goes back
    }

    [Fact] public void A_cancelled_stay_takes_no_more_money()
    {
        var r = Reservation.Book(1, 1, P(2, 5), 100m, Now);
        r.Cancel();
        Assert.Throws<ReservationRuleViolation>(() => r.AddPayment(10m, PaymentMethod.Cash, Now));
    }
}

public class ClientAccountTests : IDisposable
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:");
    private readonly HotelDbContext _db;
    private readonly RegisterClient _register;
    private readonly SignInClient _signIn;

    public ClientAccountTests()
    {
        _conn.Open();
        _db = new HotelDbContext(new DbContextOptionsBuilder<HotelDbContext>().UseSqlite(_conn).Options);
        _db.Database.EnsureCreated();
        var clients = new ClientRepository(_db);
        var hasher = new Pbkdf2PasswordHasher();
        _register = new RegisterClient(clients, hasher, new EfUnitOfWork(_db));
        _signIn = new SignInClient(clients, hasher);
    }

    [Fact] public async Task Register_then_login_works_and_password_is_not_stored_in_clear()
    {
        var c = await _register.CallAsync(" Sam@Test.com ", "Sam", "0600", "secret123");
        Assert.Equal("sam@test.com", c.Email);
        Assert.DoesNotContain("secret123", c.PasswordHash);
        Assert.NotNull(await _signIn.CallAsync("sam@test.com", "secret123"));
        Assert.Null(await _signIn.CallAsync("sam@test.com", "wrong-password"));
    }

    [Fact] public async Task Duplicate_email_and_weak_password_are_rejected()
    {
        await _register.CallAsync("a@b.c", "A", "1", "secret123");
        await Assert.ThrowsAsync<RuleViolation>(() => _register.CallAsync("A@B.C", "A", "1", "secret123"));
        await Assert.ThrowsAsync<InvalidRequest>(() => _register.CallAsync("x@y.z", "X", "1", "short"));
    }

    [Fact] public void Hasher_uses_random_salt()
    {
        var h = new Pbkdf2PasswordHasher();
        Assert.NotEqual(h.Hash("same"), h.Hash("same"));
        Assert.True(h.Verify("same", h.Hash("same")));
    }

    public void Dispose() { _db.Dispose(); _conn.Dispose(); }
}
