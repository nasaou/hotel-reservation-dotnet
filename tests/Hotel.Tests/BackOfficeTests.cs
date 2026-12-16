using Hotel.Application;
using Hotel.Application.Reservations;
using Hotel.Domain;
using Hotel.Domain.Reservations;
using Hotel.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class BackOfficeTests : IDisposable
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:");
    private readonly HotelDbContext _db;
    private readonly FakeClock _clock = new();   // 2026-12-05
    private readonly StaffService _staff;
    private readonly CatalogService _catalog;
    private readonly SearchReservations _search;
    private readonly ChangeReservationStatus _status;
    private readonly RecordPayment _pay;
    private readonly DashboardService _dash;
    private readonly DataExchangeService _data;
    private static DateOnly D(int days) => new DateOnly(2026, 12, 5).AddDays(days);

    public BackOfficeTests()
    {
        _conn.Open();
        _db = new HotelDbContext(new DbContextOptionsBuilder<HotelDbContext>().UseSqlite(_conn).Options);
        _db.Database.EnsureCreated();
        var uow = new EfUnitOfWork(_db);
        var reservations = new ReservationRepository(_db);
        _staff = new StaffService(new UserRepository(_db), new Pbkdf2PasswordHasher(), uow);
        _catalog = new CatalogService(new RoomTypeRepository(_db), new RoomRepository(_db), uow);
        _search = new SearchReservations(reservations);
        _status = new ChangeReservationStatus(reservations, uow);
        _pay = new RecordPayment(reservations, uow, _clock);
        _dash = new DashboardService(new RoomRepository(_db), reservations, new PaymentRepository(_db), _clock);
        _data = new DataExchangeService(reservations, new ClosedXmlReservationExporter(), _catalog);
    }

    private async Task<Reservation> Seed(int inDays, int outDays, string client = "Ann", ReservationStatus st = ReservationStatus.Pending)
    {
        var t = _db.RoomTypes.FirstOrDefault() ?? _db.RoomTypes.Add(new RoomType { Name = "Double", PricePerNight = 100m, Capacity = 2 }).Entity;
        var room = _db.Rooms.FirstOrDefault() ?? _db.Rooms.Add(new Room { Number = "101", RoomType = t }).Entity;
        var c = _db.Clients.FirstOrDefault(x => x.FullName == client) ?? _db.Clients.Add(new Client { Email = client.ToLower() + "@x.io", FullName = client }).Entity;
        await _db.SaveChangesAsync();

        var r = Reservation.Book(c.Id, room.Id, StayPeriod.Create(D(inDays), D(outDays)), 100m, _clock.UtcNow);
        if (st is ReservationStatus.Confirmed or ReservationStatus.CheckedIn or ReservationStatus.CheckedOut) r.Confirm();
        if (st is ReservationStatus.CheckedIn or ReservationStatus.CheckedOut) r.MarkCheckedIn();
        if (st is ReservationStatus.CheckedOut) r.MarkCheckedOut();
        if (st is ReservationStatus.Cancelled) r.Cancel();
        _db.Reservations.Add(r);
        await _db.SaveChangesAsync();
        return r;
    }

    [Fact] public async Task Staff_create_authenticate_and_duplicate()
    {
        await _staff.CreateAsync("Boss@Hotel.io", "Boss", "longpassword", UserRole.Admin);
        Assert.NotNull(await _staff.AuthenticateAsync("boss@hotel.io", "longpassword"));
        Assert.Null(await _staff.AuthenticateAsync("boss@hotel.io", "wrong"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _staff.CreateAsync("boss@hotel.io", "X", "longpassword", UserRole.Employee));
        await Assert.ThrowsAsync<ArgumentException>(() => _staff.CreateAsync("a@b.c", "X", "short", UserRole.Employee));
    }

    [Fact] public async Task Last_admin_cannot_be_deleted()
    {
        var a = await _staff.CreateAsync("a@h.io", "A", "longpassword", UserRole.Admin);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _staff.DeleteAsync(a.Id));
        var b = await _staff.CreateAsync("b@h.io", "B", "longpassword", UserRole.Admin);
        await _staff.DeleteAsync(a.Id);
        Assert.Single((await _staff.SearchAsync(null)).Items);
    }

    [Fact] public async Task Staff_search_pages_results()
    {
        for (var i = 0; i < 5; i++) await _staff.CreateAsync($"e{i}@h.io", $"Emp {i}", "longpassword", UserRole.Employee);
        var p = await _staff.SearchAsync("emp", 2, 2);
        Assert.Equal(5, p.Total); Assert.Equal(2, p.Items.Count); Assert.Equal(3, p.TotalPages);
    }

    [Fact] public async Task Catalog_rejects_duplicates_and_bad_prices()
    {
        var t = await _catalog.AddTypeAsync("Suite", "big", 200m, 4, null);
        await Assert.ThrowsAnyAsync<Exception>(() => _catalog.AddTypeAsync("suite", "x", 10m, 2, null));
        await Assert.ThrowsAnyAsync<Exception>(() => _catalog.AddTypeAsync("Bad", "x", -5m, 2, null));
        await _catalog.AddRoomAsync("201", t.Id);
        await Assert.ThrowsAnyAsync<Exception>(() => _catalog.AddRoomAsync("201", t.Id));
        await _catalog.SetRoomActiveAsync("201", false);
        Assert.False((await _catalog.ListRoomsAsync()).Single().IsActive);
    }

    [Fact] public async Task Payments_cannot_exceed_balance()
    {
        var r = await Seed(1, 3);                                          // total 200
        await _pay.CallAsync(r.Id, 150m, PaymentMethod.Cash);
        await Assert.ThrowsAsync<ReservationRuleViolation>(() => _pay.CallAsync(r.Id, 60m, PaymentMethod.Card));
        await _pay.CallAsync(r.Id, 50m, PaymentMethod.Card);
        var loaded = (await _search.CallAsync(new ReservationQuery())).Items.Single();
        Assert.Equal(0m, loaded.Balance);
        Assert.Equal(2, loaded.Payments.Count);
    }

    [Fact] public async Task Status_machine_blocks_illegal_moves()
    {
        var r = await Seed(1, 3);
        await Assert.ThrowsAsync<ReservationRuleViolation>(() => _status.CallAsync(r.Id, ReservationStatus.CheckedOut));
        await _status.CallAsync(r.Id, ReservationStatus.CheckedIn);
        await _status.CallAsync(r.Id, ReservationStatus.CheckedOut);
        await Assert.ThrowsAsync<ReservationRuleViolation>(() => _status.CallAsync(r.Id, ReservationStatus.Cancelled));
    }

    [Fact] public async Task Search_filters_sorts_and_pages()
    {
        await Seed(1, 2, "Zoe"); await Seed(3, 4, "Ann"); await Seed(5, 6, "Bob", ReservationStatus.Confirmed);
        Assert.Equal(3, (await _search.CallAsync(new ReservationQuery())).Total);
        Assert.Single((await _search.CallAsync(new ReservationQuery(Text: "bob"))).Items);
        Assert.Single((await _search.CallAsync(new ReservationQuery(Status: ReservationStatus.Confirmed))).Items);
        var byClient = await _search.CallAsync(new ReservationQuery(SortBy: "client"));
        Assert.Equal(new[] { "Ann", "Bob", "Zoe" }, byClient.Items.Select(x => x.Client!.FullName));
        var desc = await _search.CallAsync(new ReservationQuery(Descending: true), 1, 2);
        Assert.Equal(D(5), desc.Items[0].CheckIn); Assert.Equal(2, desc.Items.Count);
        Assert.Single((await _search.CallAsync(new ReservationQuery(From: D(3), To: D(4)))).Items);
    }

    [Fact] public async Task Dashboard_counts_and_alerts()
    {
        await Seed(0, 2, "Ann", ReservationStatus.CheckedIn);              // in house tonight, arrived today
        await Seed(1, 3, "Bob");                                           // arrives tomorrow, unpaid -> warning
        await Seed(-3, -1, "Cy", ReservationStatus.CheckedIn);             // should have left -> danger
        var s = await _dash.GetStatsAsync();
        Assert.Equal(1, s.ActiveRooms); Assert.Equal(1, s.OccupiedTonight); Assert.Equal(1.0, s.OccupancyRate);
        var alerts = await _dash.GetAlertsAsync();
        Assert.Contains(alerts, a => a.Level == "warning" && a.Message.Contains("arrives"));
        Assert.Contains(alerts, a => a.Level == "danger" && a.Message.Contains("should have checked out"));
    }

    [Fact] public async Task Overlap_queries_agree_with_the_domain_rule()
    {
        var t = new RoomType { Name = "Overlap", PricePerNight = 10m, Capacity = 1 };
        var room = new Room { Number = "901", RoomType = t };
        var guest = new Client { Email = "ov@x.io", FullName = "Ov" };
        _db.AddRange(t, room, guest);
        await _db.SaveChangesAsync();
        var stay = Reservation.Book(guest.Id, room.Id, StayPeriod.Create(D(2), D(5)), 10m, _clock.UtcNow);
        stay.Confirm();
        _db.Reservations.Add(stay);
        await _db.SaveChangesAsync();
        var repo = new ReservationRepository(_db);

        // Every window is checked against the domain rule, so the SQL predicate and
        // StayPeriod.Overlaps cannot drift apart without a test failing.
        var windows = new[] { (1, 2), (1, 3), (2, 3), (2, 5), (3, 4), (5, 6), (4, 7), (0, 9) };
        foreach (var (a, b) in windows)
        {
            var window = StayPeriod.Create(D(a), D(b));
            var expected = window.Overlaps(StayPeriod.Create(D(2), D(5)));
            Assert.Equal(expected, (await repo.GetBusyRoomIdsAsync(window)).Contains(room.Id));
            Assert.Equal(expected, (await repo.ListOverlappingAsync(window)).Any(r => r.Id == stay.Id));
        }

        // A cancelled stay never blocks a room, in either query.
        await _db.Reservations.Where(r => r.Id == stay.Id)
            .ExecuteUpdateAsync(u => u.SetProperty(r => r.Status, ReservationStatus.Cancelled));
        Assert.Empty(await repo.GetBusyRoomIdsAsync(StayPeriod.Create(D(2), D(5))));
        Assert.Empty(await repo.ListOverlappingAsync(StayPeriod.Create(D(2), D(5))));
    }

    [Fact] public async Task Csv_export_escapes_and_blocks_formula_injection()
    {
        await Seed(1, 2, "=EVIL(1)");
        var csv = await _data.ExportReservationsCsvAsync();
        Assert.Contains("'=EVIL(1)", csv); Assert.StartsWith("Code,Client", csv);
    }

    [Fact] public async Task Excel_export_is_a_real_xlsx()
    {
        var r = await Seed(1, 3);
        var bytes = await _data.ExportReservationsExcelAsync();
        Assert.Equal((byte)'P', bytes[0]); Assert.Equal((byte)'K', bytes[1]);     // zip header
        using var wb = new ClosedXML.Excel.XLWorkbook(new MemoryStream(bytes));
        Assert.Equal(r.Code.Value, wb.Worksheet(1).Cell(2, 1).GetString());
    }

    [Fact] public async Task Csv_import_keeps_good_lines_and_reports_bad_ones()
    {
        var csv = "name,description,price,capacity\nSingle,\"Small, cosy\",60,1\nBroken,line\nSingle,dup,70,1\nSuite,Big,250.5,4\n";
        var res = await _data.ImportRoomTypesCsvAsync(csv);
        Assert.Equal(2, res.Added); Assert.Equal(1, res.Skipped); Assert.Single(res.Errors);
        Assert.Equal("Small, cosy", (await _catalog.ListTypesAsync()).Single(t => t.Name == "Single").Description);
    }

    public void Dispose() { _db.Dispose(); _conn.Dispose(); }
}

public class ClientAdminTests : IDisposable
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:");
    private readonly HotelDbContext _db;
    private readonly ClientAdminService _svc;
    public ClientAdminTests()
    {
        _conn.Open();
        _db = new HotelDbContext(new DbContextOptionsBuilder<HotelDbContext>().UseSqlite(_conn).Options);
        _db.Database.EnsureCreated();
        _svc = new ClientAdminService(new ClientRepository(_db), new Pbkdf2PasswordHasher(), new EfUnitOfWork(_db));
    }
    [Fact] public async Task Create_update_search_delete()
    {
        var c = await _svc.CreateAsync("Zed@X.io", "Zed", "0600");
        await Assert.ThrowsAsync<InvalidOperationException>(() => _svc.CreateAsync("zed@x.io", "Other", ""));
        await _svc.UpdateAsync(c.Id, "Zed Z", "0611");
        Assert.Equal("Zed Z", (await _svc.SearchAsync("zed")).Items.Single().FullName);
        await _svc.DeleteAsync(c.Id);
        Assert.Empty((await _svc.SearchAsync(null)).Items);
    }
    [Fact] public async Task Client_with_reservation_cannot_be_deleted()
    {
        var c = await _svc.CreateAsync("a@x.io", "A", "");
        var t = new RoomType { Name = "D", PricePerNight = 50m, Capacity = 2 }; var room = new Room { Number = "1", RoomType = t };
        _db.AddRange(t, room);
        await _db.SaveChangesAsync();
        var r = Reservation.Book(c.Id, room.Id, StayPeriod.Create(new(2026, 12, 6), new(2026, 12, 7)), 50m, DateTime.UtcNow);
        _db.Reservations.Add(r);
        await _db.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => _svc.DeleteAsync(c.Id));
    }
    public void Dispose() { _db.Dispose(); _conn.Dispose(); }
}
