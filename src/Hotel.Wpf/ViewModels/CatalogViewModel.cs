using System.Collections.ObjectModel;
using Hotel.Application.UseCases.Inventory;
using Hotel.Application.UseCases.Reporting;
using Hotel.Domain.Models.Inventory;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Wpf.ViewModels;

public class CatalogViewModel : ViewModelBase
{
    private readonly IScopeRunner _run; private readonly IDialogs _dlg;
    private string _typeName = "", _typeDesc = "", _typePrice = "", _typeCap = "2", _roomNumber = "";
    private RoomType? _selType; private Room? _selRoom;
    public ObservableCollection<RoomType> Types { get; } = new();
    public ObservableCollection<Room> Rooms { get; } = new();
    public string TypeName { get => _typeName; set => Set(ref _typeName, value); }
    public string TypeDesc { get => _typeDesc; set => Set(ref _typeDesc, value); }
    public string TypePrice { get => _typePrice; set => Set(ref _typePrice, value); }
    public string TypeCapacity { get => _typeCap; set => Set(ref _typeCap, value); }
    public string RoomNumber { get => _roomNumber; set => Set(ref _roomNumber, value); }
    public RoomType? SelectedType { get => _selType; set => Set(ref _selType, value); }
    public Room? SelectedRoom { get => _selRoom; set => Set(ref _selRoom, value); }
    public System.Windows.Input.ICommand RefreshCommand { get; }
    public System.Windows.Input.ICommand AddTypeCommand { get; }
    public System.Windows.Input.ICommand AddRoomCommand { get; }
    public System.Windows.Input.ICommand ToggleRoomCommand { get; }
    public System.Windows.Input.ICommand ImportCsvCommand { get; }

    public CatalogViewModel(IScopeRunner run, IDialogs dlg)
    {
        _run = run; _dlg = dlg;
        RefreshCommand = new RelayCommand(Load);
        AddTypeCommand = new RelayCommand(async () =>
        {
            if (!decimal.TryParse(TypePrice, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var price) || !int.TryParse(TypeCapacity, out var cap))
            { _dlg.Error("Price and capacity must be numbers."); return; }
            if (await _run.RunAsync(sp => sp.GetRequiredService<AddRoomType>().CallAsync(TypeName, TypeDesc, price, cap, null)) != null)
            { TypeName = TypeDesc = TypePrice = ""; await Load(); }
        });
        AddRoomCommand = new RelayCommand(async () =>
        {
            if (SelectedType == null) { _dlg.Error("Select a room type first."); return; }
            var t = SelectedType.Id;
            if (await _run.RunAsync(sp => sp.GetRequiredService<AddRoom>().CallAsync(RoomNumber, t)) != null) { RoomNumber = ""; await Load(); }
        });
        ToggleRoomCommand = new RelayCommand(async () =>
        {
            if (SelectedRoom == null) return;
            var r = SelectedRoom;
            if (await _run.RunAsync(sp => sp.GetRequiredService<SetRoomActive>().CallAsync(r.Number, !r.IsActive))) await Load();
        }, () => SelectedRoom != null);
        ImportCsvCommand = new RelayCommand(async () =>
        {
            var path = _dlg.OpenFile("CSV|*.csv"); if (path == null) return;
            var csv = await System.IO.File.ReadAllTextAsync(path);
            var res = await _run.RunAsync(sp => sp.GetRequiredService<ImportRoomTypesCsv>().CallAsync(csv));
            if (res == null) return;
            _dlg.Info($"Added {res.Added}, skipped {res.Skipped} existing, {res.Errors.Count} bad line(s)." + (res.Errors.Count > 0 ? "\n" + string.Join("\n", res.Errors) : ""));
            await Load();
        });
    }

    public async Task Load()
    {
        var types = await _run.RunAsync(sp => sp.GetRequiredService<ListRoomTypes>().CallAsync());
        var rooms = await _run.RunAsync(sp => sp.GetRequiredService<ListRooms>().CallAsync());
        Types.Clear(); foreach (var t in types ?? new()) Types.Add(t);
        Rooms.Clear(); foreach (var r in rooms ?? new()) Rooms.Add(r);
    }
}
