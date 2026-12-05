using Hotel.Application;
using Hotel.Application.Abstractions;
using Hotel.Domain;
using Hotel.Infrastructure;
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

public class BookingServiceTests : IDisposable
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:");
    private readonly HotelDbContext _db;
    private readonly BookingService _svc;
    private readonly FakeEmail _email = new();
    private static DateOnly D(int days) => new DateOnly(2026, 12, 5).AddDays(days);

    public BookingServiceTests()
    {
        _conn.Open();
        _db = new HotelDbContext(new DbContextOptionsBuilder<HotelDbContext>().UseSqlite(_conn).Options);
        _db.Database.EnsureCreated();
        var t = new RoomType { Name = "Double", PricePerNight = 100m, Capacity = 2 };
        _db.RoomTypes.Add(t);
        _db.Rooms.Add(new Room { Number = "101", RoomType = t });
        _db.Clients.Add(new Client { Email = "a@b.c", FullName = "A" });
        _db.SaveChanges();
        _svc = new BookingService(new RoomRepository(_db), new ReservationRepository(_db),
            new ClientRepository(_db), new EfUnitOfWork(_db), new FakeClock(), _email,
            new QuestPdfVoucherGenerator(new QrCoderGenerator()));
    }

    [Fact] public void Back_to_back_is_not_overlap() => Assert.False(StayRules.Overlaps(D(1), D(3), D(3), D(5)));
    [Fact] public void Inside_is_overlap() => Assert.True(StayRules.Overlaps(D(1), D(5), D(2), D(3)));

    [Fact] public async Task Book_computes_total_sends_email_and_blocks_double_booking()
    {
        var r = await _svc.BookAsync(1, 1, D(2), D(5));
        Assert.Equal(300m, r.TotalPrice);
        Assert.Single(_email.Sent);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _svc.BookAsync(1, 1, D(4), D(6)));
    }

    [Fact] public async Task Confirmation_email_has_details_and_pdf_voucher()
    {
        var r = await _svc.BookAsync(1, 1, D(2), D(5));
        var (body, files) = Assert.Single(_email.Details);
        Assert.Contains("Hello A", body);
        Assert.Contains(r.Code, body);
        Assert.Contains("Room: 101 (Double)", body);
        Assert.Contains("Nights: 3", body);
        Assert.Contains("Total: 300.00", body);
        var pdf = Assert.Single(files!);
        Assert.Equal($"voucher-{r.Code}.pdf", pdf.FileName);
        Assert.Equal("application/pdf", pdf.ContentType);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf.Content, 0, 4));
    }

    [Fact] public async Task Back_to_back_stays_are_allowed()
    {
        await _svc.BookAsync(1, 1, D(2), D(5));
        Assert.Equal(200m, (await _svc.BookAsync(1, 1, D(5), D(7))).TotalPrice);
    }

    [Fact] public async Task Cancel_frees_the_room()
    {
        var r = await _svc.BookAsync(1, 1, D(2), D(5));
        await _svc.CancelAsync(r.Id);
        Assert.Single(await _svc.FindAvailableRoomsAsync(D(2), D(5)));
    }

    [Fact] public async Task Validation_rules()
    {
        Assert.Empty(await _svc.FindAvailableRoomsAsync(D(2), D(5), guests: 3));
        await Assert.ThrowsAsync<ArgumentException>(() => _svc.FindAvailableRoomsAsync(D(5), D(2)));
        await Assert.ThrowsAsync<ArgumentException>(() => _svc.BookAsync(1, 1, D(-1), D(1)));
        await Assert.ThrowsAsync<ArgumentException>(() => _svc.BookAsync(99, 1, D(1), D(2)));
    }

    [Fact] public async Task Voucher_pdf_only_for_owner()
    {
        var r = await _svc.BookAsync(1, 1, D(2), D(5));
        var pdf = await _svc.GetVoucherPdfAsync(r.Id, 1);
        Assert.NotNull(pdf);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf!, 0, 4));
        Assert.Null(await _svc.GetVoucherPdfAsync(r.Id, 2));
    }

    [Fact] public void Qr_is_a_png()
    {
        var png = new QrCoderGenerator().GeneratePng("HB-TEST");
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png[..4]);
    }

    public void Dispose() { _db.Dispose(); _conn.Dispose(); }
}

public class ClientAccountServiceTests : IDisposable
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:");
    private readonly HotelDbContext _db;
    private readonly ClientAccountService _svc;

    public ClientAccountServiceTests()
    {
        _conn.Open();
        _db = new HotelDbContext(new DbContextOptionsBuilder<HotelDbContext>().UseSqlite(_conn).Options);
        _db.Database.EnsureCreated();
        _svc = new ClientAccountService(new ClientRepository(_db), new Pbkdf2PasswordHasher(), new EfUnitOfWork(_db));
    }

    [Fact] public async Task Register_then_login_works_and_password_is_not_stored_in_clear()
    {
        var c = await _svc.RegisterAsync(" Sam@Test.com ", "Sam", "0600", "secret123");
        Assert.Equal("sam@test.com", c.Email);
        Assert.DoesNotContain("secret123", c.PasswordHash);
        Assert.NotNull(await _svc.LoginAsync("sam@test.com", "secret123"));
        Assert.Null(await _svc.LoginAsync("sam@test.com", "wrong-password"));
    }

    [Fact] public async Task Duplicate_email_and_weak_password_are_rejected()
    {
        await _svc.RegisterAsync("a@b.c", "A", "1", "secret123");
        await Assert.ThrowsAsync<InvalidOperationException>(() => _svc.RegisterAsync("A@B.C", "A", "1", "secret123"));
        await Assert.ThrowsAsync<ArgumentException>(() => _svc.RegisterAsync("x@y.z", "X", "1", "short"));
    }

    [Fact] public void Hasher_uses_random_salt()
    {
        var h = new Pbkdf2PasswordHasher();
        Assert.NotEqual(h.Hash("same"), h.Hash("same"));
        Assert.True(h.Verify("same", h.Hash("same")));
    }

    public void Dispose() { _db.Dispose(); _conn.Dispose(); }
}
