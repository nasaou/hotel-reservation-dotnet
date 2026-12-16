using System.Windows;
using Hotel.Domain.Ports.Persistence;
using Hotel.Infrastructure.Composition;
using Hotel.Wpf.ViewModels;
using Hotel.Wpf.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Wpf;

/// Composition root: the only place that knows concrete classes.
public partial class App : System.Windows.Application
{
    public static ServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var dir = Environment.GetEnvironmentVariable("HOTEL_DATA_DIR")
                  ?? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HotelApp");
        System.IO.Directory.CreateDirectory(dir);

        var sc = new ServiceCollection();
        sc.AddHotel(System.IO.Path.Combine(dir, "hotel.db"), System.IO.Path.Combine(dir, "emails.log"));
        sc.AddSingleton<IDialogs, Dialogs>();
        sc.AddSingleton<IScopeRunner, ScopeRunner>();
        sc.AddSingleton(_ => new FileLog(System.IO.Path.Combine(dir, "app.log")));
        sc.AddTransient<LoginViewModel>();
        sc.AddTransient<DashboardViewModel>();
        sc.AddTransient<ReservationsViewModel>();
        sc.AddTransient<CatalogViewModel>();
        sc.AddTransient<StaffViewModel>();
        sc.AddTransient<ClientsViewModel>();
        Services = sc.BuildServiceProvider();

        // Schema and demo data through the port: this project never names a DbContext.
        Services.GetRequiredService<IDatabaseInitializer>().Initialize();

        // The login dialog would otherwise become MainWindow and closing it would end the app.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        var login = new LoginWindow { DataContext = Services.GetRequiredService<LoginViewModel>() };
        if (login.ShowDialog() != true) { Shutdown(); return; }
        var main = new MainWindow(Services);
        MainWindow = main;
        main.Show();
        ShutdownMode = ShutdownMode.OnMainWindowClose;
    }
}
