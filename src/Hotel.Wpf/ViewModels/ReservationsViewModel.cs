using System.Collections.ObjectModel;
using Hotel.Application.UseCases.Reporting;
using Hotel.Application.UseCases.Reservations;
using Hotel.Domain.Models.Clients;
using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Models.Reservations;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Wpf.ViewModels;

public record ReservationRow(int Id, string Code, string Client, string Room, string CheckIn, string CheckOut,
                             decimal Total, decimal Paid, decimal Balance, ReservationStatus Status);

public class ReservationsViewModel : ViewModelBase
{
    private readonly IScopeRunner _run; private readonly IDialogs _dlg;
    private string _text = "", _sort = "checkin", _paymentText = "";
    private ReservationStatus? _status; private bool _desc; private int _page = 1, _totalPages = 1, _total;
    private ReservationRow? _selected; private PaymentMethod _method = PaymentMethod.Cash;
    private const int PageSize = 15;

    public ObservableCollection<ReservationRow> Items { get; } = new();
    public ReservationStatus?[] StatusChoices { get; } = new ReservationStatus?[] { null }.Concat(Enum.GetValues<ReservationStatus>().Select(s => (ReservationStatus?)s)).ToArray();
    public string[] SortChoices { get; } = { "checkin", "code", "client", "status" };
    public PaymentMethod[] MethodChoices { get; } = Enum.GetValues<PaymentMethod>();

    public string Text { get => _text; set => Set(ref _text, value); }
    public ReservationStatus? StatusFilter { get => _status; set => Set(ref _status, value); }
    public string SortBy { get => _sort; set => Set(ref _sort, value); }
    public bool Descending { get => _desc; set => Set(ref _desc, value); }
    public ReservationRow? Selected { get => _selected; set => Set(ref _selected, value); }
    public string PaymentText { get => _paymentText; set => Set(ref _paymentText, value); }
    public PaymentMethod Method { get => _method; set => Set(ref _method, value); }
    public string PageInfo => $"Page {_page} / {_totalPages}  ({_total} reservations)";

    public System.Windows.Input.ICommand SearchCommand { get; }
    public System.Windows.Input.ICommand PrevCommand { get; }
    public System.Windows.Input.ICommand NextCommand { get; }
    public System.Windows.Input.ICommand CheckInCommand { get; }
    public System.Windows.Input.ICommand CheckOutCommand { get; }
    public System.Windows.Input.ICommand CancelCommand { get; }
    public System.Windows.Input.ICommand PayCommand { get; }
    public System.Windows.Input.ICommand ExportCsvCommand { get; }
    public System.Windows.Input.ICommand ExportExcelCommand { get; }

    private ReservationQuery Query => new(string.IsNullOrWhiteSpace(Text) ? null : Text, StatusFilter, null, null, SortBy, Descending);

    public ReservationsViewModel(IScopeRunner run, IDialogs dlg)
    {
        _run = run; _dlg = dlg;
        SearchCommand = new RelayCommand(() => { _page = 1; return Load(); });
        PrevCommand = new RelayCommand(() => { if (_page > 1) _page--; return Load(); });
        NextCommand = new RelayCommand(() => { if (_page < _totalPages) _page++; return Load(); });
        CheckInCommand = new RelayCommand(() => Move(ReservationStatus.CheckedIn), () => Selected != null);
        CheckOutCommand = new RelayCommand(() => Move(ReservationStatus.CheckedOut), () => Selected != null);
        CancelCommand = new RelayCommand(() => Move(ReservationStatus.Cancelled), () => Selected != null);
        PayCommand = new RelayCommand(Pay, () => Selected != null);
        ExportCsvCommand = new RelayCommand(async () =>
        {
            var path = _dlg.SaveFile("CSV|*.csv", "reservations.csv"); if (path == null) return;
            var csv = await _run.RunAsync(sp => sp.GetRequiredService<ExportReservationsCsv>().CallAsync(Query));
            if (csv != null) { await System.IO.File.WriteAllTextAsync(path, csv); _dlg.Info("Exported to " + path); }
        });
        ExportExcelCommand = new RelayCommand(async () =>
        {
            var path = _dlg.SaveFile("Excel|*.xlsx", "reservations.xlsx"); if (path == null) return;
            var bytes = await _run.RunAsync(sp => sp.GetRequiredService<ExportReservationsExcel>().CallAsync(Query));
            if (bytes != null) { await System.IO.File.WriteAllBytesAsync(path, bytes); _dlg.Info("Exported to " + path); }
        });
    }

    public async Task Load()
    {
        var page = await _run.RunAsync(sp => sp.GetRequiredService<SearchReservations>().CallAsync(Query, _page, PageSize));
        if (page == null) return;
        _total = page.Total; _totalPages = Math.Max(1, page.TotalPages); _page = Math.Min(_page, _totalPages);
        Items.Clear();
        foreach (var r in page.Items)
            Items.Add(new ReservationRow(r.Id, r.Code.Value, r.Client?.FullName ?? "", r.Room?.Number ?? "", r.CheckIn.ToString("yyyy-MM-dd"),
                r.CheckOut.ToString("yyyy-MM-dd"), r.TotalPrice, r.AmountPaid, r.Balance, r.Status));
        Raise(nameof(PageInfo));
    }

    private async Task Move(ReservationStatus next)
    {
        if (Selected == null) return;
        if (await _run.RunAsync(sp => sp.GetRequiredService<ChangeReservationStatus>().CallAsync(Selected.Id, next))) await Load();
    }

    private async Task Pay()
    {
        if (Selected == null) return;
        if (!decimal.TryParse(PaymentText, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var amount))
        { _dlg.Error("Enter the amount as a number, e.g. 120.50"); return; }
        var id = Selected.Id;
        if (await _run.RunAsync(sp => sp.GetRequiredService<RecordPayment>().CallAsync(id, amount, Method)) != null)
        { PaymentText = ""; await Load(); }
    }
}
