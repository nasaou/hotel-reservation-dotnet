using System.Windows;
using System.Windows.Controls;
using Hotel.Wpf.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Wpf.Views;

/// Code-behind only wires view models to the window and loads each tab when it is first shown.
public partial class MainWindow : Window
{
    public DashboardViewModel Dashboard { get; }
    public ReservationsViewModel Reservations { get; }
    public CatalogViewModel Catalog { get; }
    public ClientsViewModel Clients { get; }
    public StaffViewModel Staff { get; }

    public MainWindow(IServiceProvider sp)
    {
        Dashboard = sp.GetRequiredService<DashboardViewModel>();
        Reservations = sp.GetRequiredService<ReservationsViewModel>();
        Catalog = sp.GetRequiredService<CatalogViewModel>();
        Clients = sp.GetRequiredService<ClientsViewModel>();
        Staff = sp.GetRequiredService<StaffViewModel>();
        DataContext = this;
        InitializeComponent();
        Staff.GetPassword = () => NewPwd.Password;
        NewPwd.PasswordChanged += (_, _) => PwdHint.Visibility =
            string.IsNullOrEmpty(NewPwd.Password) ? Visibility.Visible : Visibility.Collapsed;
        Loaded += async (_, _) => await Refresh(0);
        Tabs.SelectionChanged += async (s, e) => { if (e.OriginalSource == Tabs) await Refresh(Tabs.SelectedIndex); };
    }

    private Task RefreshDashboard() { Dashboard.RefreshCommand.Execute(null); return Task.CompletedTask; }

    private Task Refresh(int tab) => tab switch
    {
        0 => RefreshDashboard(),
        1 => Reservations.Load(), 2 => Catalog.Load(), 3 => Clients.Load(), 4 => Staff.Load(), _ => Task.CompletedTask
    };
}
