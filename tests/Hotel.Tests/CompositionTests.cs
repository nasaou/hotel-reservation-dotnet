using Hotel.Application.UseCases.Clients;
using Hotel.Application.UseCases.Inventory;
using Hotel.Application.UseCases.Reporting;
using Hotel.Application.UseCases.Reservations;
using Hotel.Application.UseCases.Staff;
using Hotel.Domain.Ports.Documents;
using Hotel.Domain.Ports.Persistence;
using Hotel.Domain.Ports.Platform;
using Hotel.Infrastructure.Composition;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

/// <summary>
/// The one call both screens make has to be able to build every use case. A missing
/// registration would otherwise only show up the first time a button is pressed.
/// </summary>
public class CompositionTests
{
    [Fact] public void AddHotel_can_build_every_use_case_and_every_adapter()
    {
        var path = Path.Combine(Path.GetTempPath(), $"hotel-composition-{Guid.NewGuid():N}.db");
        var services = new ServiceCollection();
        services.AddHotel(path, path + ".emails.log");

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;

        // Reservations
        Assert.NotNull(sp.GetRequiredService<FindAvailableRooms>());
        Assert.NotNull(sp.GetRequiredService<BookRoom>());
        Assert.NotNull(sp.GetRequiredService<CancelReservation>());
        Assert.NotNull(sp.GetRequiredService<ChangeReservationStatus>());
        Assert.NotNull(sp.GetRequiredService<RecordPayment>());
        Assert.NotNull(sp.GetRequiredService<SearchReservations>());
        Assert.NotNull(sp.GetRequiredService<GetReservationForClient>());
        Assert.NotNull(sp.GetRequiredService<ListReservationsForClient>());
        Assert.NotNull(sp.GetRequiredService<GetReservationVoucher>());

        // Clients
        Assert.NotNull(sp.GetRequiredService<RegisterClient>());
        Assert.NotNull(sp.GetRequiredService<SignInClient>());
        Assert.NotNull(sp.GetRequiredService<CreateClient>());
        Assert.NotNull(sp.GetRequiredService<UpdateClient>());
        Assert.NotNull(sp.GetRequiredService<DeleteClient>());
        Assert.NotNull(sp.GetRequiredService<SearchClients>());

        // Rooms and room types
        Assert.NotNull(sp.GetRequiredService<ListRoomTypes>());
        Assert.NotNull(sp.GetRequiredService<ListRooms>());
        Assert.NotNull(sp.GetRequiredService<AddRoomType>());
        Assert.NotNull(sp.GetRequiredService<ChangeRoomTypePrice>());
        Assert.NotNull(sp.GetRequiredService<AddRoom>());
        Assert.NotNull(sp.GetRequiredService<SetRoomActive>());

        // Staff
        Assert.NotNull(sp.GetRequiredService<CreateStaff>());
        Assert.NotNull(sp.GetRequiredService<SignInStaff>());
        Assert.NotNull(sp.GetRequiredService<SearchStaff>());
        Assert.NotNull(sp.GetRequiredService<DeleteStaff>());

        // Dashboard and exports
        Assert.NotNull(sp.GetRequiredService<BuildDashboard>());
        Assert.NotNull(sp.GetRequiredService<ExportReservationsCsv>());
        Assert.NotNull(sp.GetRequiredService<ExportReservationsExcel>());
        Assert.NotNull(sp.GetRequiredService<ImportRoomTypesCsv>());

        // Capabilities behind ports
        Assert.NotNull(sp.GetRequiredService<IClock>());
        Assert.NotNull(sp.GetRequiredService<IPasswordHasher>());
        Assert.NotNull(sp.GetRequiredService<IEmailSender>());
        Assert.NotNull(sp.GetRequiredService<IVoucherGenerator>());
        Assert.NotNull(sp.GetRequiredService<IReservationCsvExporter>());
        Assert.NotNull(sp.GetRequiredService<IReservationExcelExporter>());
        Assert.NotNull(sp.GetRequiredService<IRoomTypeCsvReader>());
        Assert.NotNull(sp.GetRequiredService<IDatabaseInitializer>());
    }
}
