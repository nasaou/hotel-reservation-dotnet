using System.Collections.ObjectModel;
using Hotel.Application.UseCases.Reporting;
using Hotel.Domain.Models.Reporting;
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
            var report = await run.RunAsync(sp => sp.GetRequiredService<BuildDashboard>().CallAsync());
            if (report == null) return;
            Stats = report.Stats;
            Alerts.Clear(); foreach (var a in report.Alerts) Alerts.Add(a);
        });
    }
}
