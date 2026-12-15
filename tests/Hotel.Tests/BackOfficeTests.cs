using Hotel.Application;
using Hotel.Application.Abstractions;
using Hotel.Domain;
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
    private readonly ReservationAdminService _admin;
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
        _admin = new ReservationAdminService(reservations, new PaymentRepository(_db), uow, _clock);
        _dash = new DashboardService(new RoomRepository(_db), reservations, new PaymentRepository(_db), _clock);
        _data = new DataExchangeService(reservations, new ClosedXmlReservationExporter(), _catalog);
    }

    private async Task<Reservation> Seed(string code, int inDays, int outDays, string client = "Ann", ReservationStatus st = ReservationStatus.Pending)
    {
        var t = _db.RoomTypes.FirstOrDefault() ?? _db.RoomTypes.Add(new RoomType { Name = "Double", PricePerNight = 100m, Capacity = 2 }).Entity;
        var room = _db.Rooms.FirstOrDefault() ?? _db.Rooms.Add(new Room { Number = "101", RoomType = t }).Entity;
        var c = _db.Clients.FirstOrDefault(x => x.FullName == client) ?? _db.Clients.Add(new Client { Email = client.ToLower() + "@x.io", FullName = client }).Entity;
        var r = new Reservation { Code = code, Client = c, Room = room, CheckIn = D(inDays), CheckOut = D(outDays), TotalPrice = 100m * (outDays - inDays), Status = st, CreatedAtUtc = _clock.UtcNow };
        _db.Reservations.Add(r); await _db.SaveChangesAsync(); return r;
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
        var r = await Seed("R1", 1, 3);                                   // total 200
        await _admin.RecordPaymentAsync(r.Id, 150m, PaymentMethod.Cash);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _admin.RecordPaymentAsync(r.Id, 60m, PaymentMethod.Card));
        await _admin.RecordPaymentAsync(r.Id, 50m, PaymentMethod.Card);
        var loaded = (await _admin.SearchAsync(new ReservationFilter())).Items.Single();
        Assert.Equal(0m, ReservationAdminService.Balance(loaded));
    }

    [Fact] public async Task Status_machine_blocks_illegal_moves()
    {
        var r = await Seed("R1", 1, 3);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _admin.ChangeStatusAsync(r.Id, ReservationStatus.CheckedOut));
        await _admin.ChangeStatusAsync(r.Id, ReservationStatus.CheckedIn);
        await _admin.ChangeStatusAsync(r.Id, ReservationStatus.CheckedOut);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _admin.ChangeStatusAsync(r.Id, ReservationStatus.Cancelled));
    }

    [Fact] public async Task Search_filters_sorts_and_pages()
    {
        await Seed("A1", 1, 2, "Zoe"); await Seed("B2", 3, 4, "Ann"); await Seed("C3", 5, 6, "Bob", ReservationStatus.Confirmed);
        Assert.Equal(3, (await _admin.SearchAsync(new ReservationFilter())).Total);
        Assert.Single((await _admin.SearchAsync(new ReservationFilter(Text: "bob"))).Items);
        Assert.Single((await _admin.SearchAsync(new ReservationFilter(Status: ReservationStatus.Confirmed))).Items);
        var byClient = await _admin.SearchAsync(new ReservationFilter(SortBy: "client"));
        Assert.Equal(new[] { "Ann", "Bob", "Zoe" }, byClient.Items.Select(x => x.Client!.FullName));
        var desc = await _admin.SearchAsync(new ReservationFilter(Descending: true), 1, 2);
        Assert.Equal("C3", desc.Items[0].Code); Assert.Equal(2, desc.Items.Count);
        Assert.Single((await _admin.SearchAsync(new ReservationFilter(From: D(3), To: D(4)))).Items);
    }

    [Fact] public async Task Dashboard_counts_and_alerts()
    {
        await Seed("T1", 0, 2, "Ann", ReservationStatus.CheckedIn);        // in house tonight, arrived today
        await Seed("T2", 1, 3, "Bob");                                     // arrives tomorrow, unpaid -> warning
        await Seed("OLD", -3, -1, "Cy", ReservationStatus.CheckedIn);      // should have left -> danger
        var s = await _dash.GetStatsAsync();
        Assert.Equal(1, s.ActiveRooms); Assert.Equal(1, s.OccupiedTonight); Assert.Equal(1.0, s.OccupancyRate);
        var alerts = await _dash.GetAlertsAsync();
        Assert.Contains(alerts, a => a.Level == "warning" && a.Message.Contains("T2"));
        Assert.Contains(alerts, a => a.Level == "danger" && a.Message.Contains("OLD"));
    }

    [Fact] public async Task Overlap_queries_agree_with_the_domain_rule()
    {
        var room = new Room { Number = "901", RoomType = new RoomType { Name = "Overlap", PricePerNight = 10m, Capacity = 1 } };
        _db.Reservations.Add(new Reservation
        {
            Code = "OV1", Room = room, Client = new Client { Email = "ov@x.io", FullName = "Ov" },
            CheckIn = D(2), CheckOut = D(5), TotalPrice = 30m, Status = ReservationStatus.Confirmed
        });
        await _db.SaveChangesAsync();
        var repo = new ReservationRepository(_db);

        // Every window is checked against the domain rule, so the SQL predicate and StayRules.Overlaps
        // cannot drift apart without a test failing.
        var windows = new[] { (1, 2), (1, 3), (2, 3), (2, 5), (3, 4), (5, 6), (4, 7), (0, 9) };
        foreach (var (a, b) in windows)
        {
            var expected = StayRules.Overlaps(D(a), D(b), D(2), D(5));
            Assert.Equal(expected, (await repo.GetBusyRoomIdsAsync(D(a), D(b))).Contains(room.Id));
            Assert.Equal(expected, (await repo.ListActiveOverlappingAsync(D(a), D(b))).Any(r => r.Code == "OV1"));
        }

        // A cancelled stay never blocks a room, in either query.
        await _db.Reservations.Where(r => r.Code == "OV1")
            .ExecuteUpdateAsync(u => u.SetProperty(r => r.Status, ReservationStatus.Cancelled));
        Assert.Empty(await repo.GetBusyRoomIdsAsync(D(2), D(5)));
        Assert.Empty(await repo.ListActiveOverlappingAsync(D(2), D(5)));
    }

    [Fact] public async Task Csv_export_escapes_and_blocks_formula_injection()
    {
        await Seed("R1", 1, 2, "=EVIL(1)");
        var csv = await _data.ExportReservationsCsvAsync();
        Assert.Contains("'=EVIL(1)", csv); Assert.StartsWith("Code,Client", csv);
    }

    [Fact] public async Task Excel_export_is_a_real_xlsx()
    {
        await Seed("R1", 1, 3);
        var bytes = await _data.ExportReservationsExcelAsync();
        Assert.Equal((byte)'P', bytes[0]); Assert.Equal((byte)'K', bytes[1]);     // zip header
        using var wb = new ClosedXML.Excel.XLWorkbook(new MemoryStream(bytes));
        Assert.Equal("R1", wb.Worksheet(1).Cell(2, 1).GetString());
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
        _db.Reservations.Add(new Reservation { Code = "R", ClientId = c.Id, Room = room, CheckIn = new(2026, 12, 6), CheckOut = new(2026, 12, 7), TotalPrice = 50m });
        await _db.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => _svc.DeleteAsync(c.Id));
    }
    public void Dispose() { _db.Dispose(); _conn.Dispose(); }
}
