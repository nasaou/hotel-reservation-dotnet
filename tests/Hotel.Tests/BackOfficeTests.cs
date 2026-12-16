using Hotel.Application.UseCases.Clients;
using Hotel.Application.UseCases.Inventory;
using Hotel.Application.UseCases.Reporting;
using Hotel.Application.UseCases.Reservations;
using Hotel.Application.UseCases.Staff;
using Hotel.Domain.Models.Clients;
using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Models.Reservations;
using Hotel.Domain.Models.Staff;
using Hotel.Domain;
using Hotel.Infrastructure.Documents;
using Hotel.Infrastructure.Persistence.Queries;
using Hotel.Infrastructure.Persistence.Repositories;
using Hotel.Infrastructure.Persistence;
using Hotel.Infrastructure.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class BackOfficeTests : IDisposable
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:");
    private readonly HotelDbContext _db;
    private readonly FakeClock _clock = new();   // 2026-12-05
    private readonly CreateStaff _createStaff;
    private readonly SignInStaff _signInStaff;
    private readonly SearchStaff _searchStaff;
    private readonly DeleteStaff _deleteStaff;
    private readonly AddRoomType _addType;
    private readonly AddRoom _addRoom;
    private readonly SetRoomActive _setRoomActive;
    private readonly ListRoomTypes _listTypes;
    private readonly ListRooms _listRooms;
    private readonly SearchReservations _search;
    private readonly ChangeReservationStatus _status;
    private readonly RecordPayment _pay;
    private readonly BuildDashboard _dashboard;
    private readonly ExportReservationsCsv _csv;
    private readonly ExportReservationsExcel _excel;
    private readonly ImportRoomTypesCsv _import;
    private static DateOnly D(int days) => new DateOnly(2026, 12, 5).AddDays(days);

    public BackOfficeTests()
    {
        _conn.Open();
        _db = new HotelDbContext(new DbContextOptionsBuilder<HotelDbContext>().UseSqlite(_conn).Options);
        _db.Database.EnsureCreated();
        var uow = new EfUnitOfWork(_db);
        var reservations = new ReservationRepository(_db);
        var rooms = new RoomRepository(_db);
        var types = new RoomTypeRepository(_db);
        var users = new UserRepository(_db);
        var hasher = new Pbkdf2PasswordHasher();

        _createStaff = new CreateStaff(users, hasher, uow);
        _signInStaff = new SignInStaff(users, hasher);
        _searchStaff = new SearchStaff(users);
        _deleteStaff = new DeleteStaff(users, uow);

        _addType = new AddRoomType(types, uow);
        _addRoom = new AddRoom(rooms, types, uow);
        _setRoomActive = new SetRoomActive(rooms, uow);
        _listTypes = new ListRoomTypes(types);
        _listRooms = new ListRooms(rooms);

        _search = new SearchReservations(reservations);
        _status = new ChangeReservationStatus(reservations, uow);
        _pay = new RecordPayment(reservations, uow, _clock);
        _dashboard = new BuildDashboard(new DashboardQueries(_db), _clock);
        _csv = new ExportReservationsCsv(new ReservationReportReader(_db), new CsvReservationExporter());
        _excel = new ExportReservationsExcel(new ReservationReportReader(_db), new ClosedXmlReservationExporter());
        _import = new ImportRoomTypesCsv(new RoomTypeCsvReader(), _addType);
    }

    private async Task<Reservation> Seed(int inDays, int outDays, string client = "Ann", ReservationStatus st = ReservationStatus.Pending)
    {
        var type = _db.RoomTypes.FirstOrDefault();
        if (type == null)
        {
            type = RoomType.Create("Double", "", 100m, 2);
            _db.RoomTypes.Add(type);
            await _db.SaveChangesAsync();
        }
        var room = _db.Rooms.FirstOrDefault();
        if (room == null)
        {
            room = Room.Create("101", type.Id);
            _db.Rooms.Add(room);
            await _db.SaveChangesAsync();
        }
        var c = _db.Clients.FirstOrDefault(x => x.FullName == client);
        if (c == null)
        {
            c = Client.Register(client.ToLower() + "@x.io", client, "", "not-a-real-hash");
            _db.Clients.Add(c);
            await _db.SaveChangesAsync();
        }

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
        await _createStaff.CallAsync("Boss@Hotel.io", "Boss", "longpassword", UserRole.Admin);
        Assert.NotNull(await _signInStaff.CallAsync("boss@hotel.io", "longpassword"));
        Assert.Null(await _signInStaff.CallAsync("boss@hotel.io", "wrong"));
        await Assert.ThrowsAsync<RuleViolation>(() => _createStaff.CallAsync("boss@hotel.io", "X", "longpassword", UserRole.Employee));
        await Assert.ThrowsAsync<InvalidRequest>(() => _createStaff.CallAsync("a@b.c", "X", "short", UserRole.Employee));
    }

    [Fact] public async Task Last_admin_cannot_be_deleted()
    {
        var a = await _createStaff.CallAsync("a@h.io", "A", "longpassword", UserRole.Admin);
        await Assert.ThrowsAsync<RuleViolation>(() => _deleteStaff.CallAsync(a.Id));
        var b = await _createStaff.CallAsync("b@h.io", "B", "longpassword", UserRole.Admin);
        await _deleteStaff.CallAsync(a.Id);
        Assert.Single((await _searchStaff.CallAsync(null)).Items);
    }

    [Fact] public async Task Staff_search_pages_results()
    {
        for (var i = 0; i < 5; i++) await _createStaff.CallAsync($"e{i}@h.io", $"Emp {i}", "longpassword", UserRole.Employee);
        var p = await _searchStaff.CallAsync("emp", 2, 2);
        Assert.Equal(5, p.Total); Assert.Equal(2, p.Items.Count); Assert.Equal(3, p.TotalPages);
    }

    [Fact] public async Task Catalog_rejects_duplicates_and_bad_prices()
    {
        var t = await _addType.CallAsync("Suite", "big", 200m, 4);
        await Assert.ThrowsAnyAsync<Exception>(() => _addType.CallAsync("suite", "x", 10m, 2));
        await Assert.ThrowsAnyAsync<Exception>(() => _addType.CallAsync("Bad", "x", -5m, 2));
        await _addRoom.CallAsync("201", t.Id);
        await Assert.ThrowsAnyAsync<Exception>(() => _addRoom.CallAsync("201", t.Id));
        await _setRoomActive.CallAsync("201", false);
        Assert.False((await _listRooms.CallAsync()).Single().IsActive);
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
        var report = await _dashboard.CallAsync();
        Assert.Equal(1, report.Stats.ActiveRooms); Assert.Equal(1, report.Stats.OccupiedTonight);
        Assert.Equal(1.0, report.Stats.OccupancyRate);
        Assert.Contains(report.Alerts, a => a.Level == "warning" && a.Message.Contains("arrives"));
        Assert.Contains(report.Alerts, a => a.Level == "danger" && a.Message.Contains("should have checked out"));
    }

    [Fact] public async Task Overlap_queries_agree_with_the_domain_rule()
    {
        var type = RoomType.Create("Overlap", "", 10m, 1);
        _db.RoomTypes.Add(type);
        await _db.SaveChangesAsync();
        var room = Room.Create("901", type.Id);
        var guest = Client.Register("ov@x.io", "Ov", "", "not-a-real-hash");
        _db.AddRange(room, guest);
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
        var csv = await _csv.CallAsync();
        Assert.Contains("'=EVIL(1)", csv); Assert.StartsWith("Code,Client", csv);
    }

    [Fact] public async Task Excel_export_is_a_real_xlsx()
    {
        var r = await Seed(1, 3);
        var bytes = await _excel.CallAsync();
        Assert.Equal((byte)'P', bytes[0]); Assert.Equal((byte)'K', bytes[1]);     // zip header
        using var wb = new ClosedXML.Excel.XLWorkbook(new MemoryStream(bytes));
        Assert.Equal(r.Code.Value, wb.Worksheet(1).Cell(2, 1).GetString());
    }

    [Fact] public async Task Csv_import_keeps_good_lines_and_reports_bad_ones()
    {
        var csv = "name,description,price,capacity\nSingle,\"Small, cosy\",60,1\nBroken,line\nSingle,dup,70,1\nSuite,Big,250.5,4\n";
        var res = await _import.CallAsync(csv);
        Assert.Equal(2, res.Added); Assert.Equal(1, res.Skipped); Assert.Single(res.Errors);
        Assert.Equal("Small, cosy", (await _listTypes.CallAsync()).Single(t => t.Name == "Single").Description);
    }

    public void Dispose() { _db.Dispose(); _conn.Dispose(); }
}

public class ClientAdminTests : IDisposable
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:");
    private readonly HotelDbContext _db;
    private readonly CreateClient _create;
    private readonly UpdateClient _update;
    private readonly DeleteClient _delete;
    private readonly SearchClients _search;

    public ClientAdminTests()
    {
        _conn.Open();
        _db = new HotelDbContext(new DbContextOptionsBuilder<HotelDbContext>().UseSqlite(_conn).Options);
        _db.Database.EnsureCreated();
        var uow = new EfUnitOfWork(_db);
        var clients = new ClientRepository(_db);
        var hasher = new Pbkdf2PasswordHasher();
        _create = new CreateClient(clients, hasher, uow);
        _update = new UpdateClient(clients, uow);
        _delete = new DeleteClient(clients, uow);
        _search = new SearchClients(clients);
    }

    [Fact] public async Task Create_update_search_delete()
    {
        var c = await _create.CallAsync("Zed@X.io", "Zed", "0600");
        await Assert.ThrowsAsync<RuleViolation>(() => _create.CallAsync("zed@x.io", "Other", ""));
        await _update.CallAsync(c.Id, "Zed Z", "0611");
        Assert.Equal("Zed Z", (await _search.CallAsync("zed")).Items.Single().FullName);
        await _delete.CallAsync(c.Id);
        Assert.Empty((await _search.CallAsync(null)).Items);
    }

    [Fact] public async Task Client_with_reservation_cannot_be_deleted()
    {
        var c = await _create.CallAsync("a@x.io", "A", "");
        var type = RoomType.Create("D", "", 50m, 2);
        _db.RoomTypes.Add(type);
        await _db.SaveChangesAsync();
        var room = Room.Create("1", type.Id);
        _db.Rooms.Add(room);
        await _db.SaveChangesAsync();
        var r = Reservation.Book(c.Id, room.Id, StayPeriod.Create(new(2026, 12, 6), new(2026, 12, 7)), 50m, DateTime.UtcNow);
        _db.Reservations.Add(r);
        await _db.SaveChangesAsync();
        await Assert.ThrowsAsync<RuleViolation>(() => _delete.CallAsync(c.Id));
    }

    public void Dispose() { _db.Dispose(); _conn.Dispose(); }
}
