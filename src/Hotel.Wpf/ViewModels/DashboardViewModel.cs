using System.Collections.ObjectModel;
using Hotel.Application;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Wpf.ViewModels;

public class DashboardViewModel : ViewModelBase
{
    private DashboardStats? _stats;
    public DashboardStats? Stats { get => _stats; set { Set(ref _stats, value); Raise(nameof(Summary)); } }
    public string Summary => Stats == null ? "" :
        $"Active rooms: {Stats.ActiveRooms}   Occupied tonight: {Stats.OccupiedTonight} ({Stats.OccupancyRate:P0})\n" +
        $"Arrivals today: {Stats.ArrivalsToday}   Departures today: {Stats.DeparturesToday}   Revenue (30 days): {Stats.RevenueLast30Days:0.00}";
    public ObservableCollection<Alert> Alerts { get; } = new();
    public System.Windows.Input.ICommand RefreshCommand { get; }

    public DashboardViewModel(IScopeRunner run)
    {
        RefreshCommand = new RelayCommand(async () =>
        {
            var s = await run.RunAsync(sp => sp.GetRequiredService<DashboardService>().GetStatsAsync());
            var a = await run.RunAsync(sp => sp.GetRequiredService<DashboardService>().GetAlertsAsync());
            Stats = s;
            Alerts.Clear(); foreach (var x in a ?? new()) Alerts.Add(x);
        });
    }
}
