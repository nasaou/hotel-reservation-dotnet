using System.Collections.ObjectModel;
using Hotel.Application;
using Hotel.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Wpf.ViewModels;

public class StaffViewModel : ViewModelBase
{
    private readonly IScopeRunner _run;
    private string _search = "", _email = "", _name = ""; private UserRole _role = UserRole.Employee; private AppUser? _sel;
    public ObservableCollection<AppUser> Users { get; } = new();
    public UserRole[] Roles { get; } = Enum.GetValues<UserRole>();
    public string Search { get => _search; set => Set(ref _search, value); }
    public string Email { get => _email; set => Set(ref _email, value); }
    public string FullName { get => _name; set => Set(ref _name, value); }
    public UserRole Role { get => _role; set => Set(ref _role, value); }
    public AppUser? Selected { get => _sel; set => Set(ref _sel, value); }
    public Func<string>? GetPassword { get; set; }
    public System.Windows.Input.ICommand SearchCommand { get; }
    public System.Windows.Input.ICommand AddCommand { get; }
    public System.Windows.Input.ICommand DeleteCommand { get; }

    public StaffViewModel(IScopeRunner run)
    {
        _run = run;
        SearchCommand = new RelayCommand(Load);
        AddCommand = new RelayCommand(async () =>
        {
            if (await _run.RunAsync(sp => sp.GetRequiredService<StaffService>().CreateAsync(Email, FullName, GetPassword?.Invoke() ?? "", Role)) != null)
            { Email = FullName = ""; await Load(); }
        });
        DeleteCommand = new RelayCommand(async () =>
        {
            if (Selected == null) return; var id = Selected.Id;
            if (await _run.RunAsync(sp => sp.GetRequiredService<StaffService>().DeleteAsync(id))) await Load();
        }, () => Selected != null);
    }

    public async Task Load()
    {
        var page = await _run.RunAsync(sp => sp.GetRequiredService<StaffService>().SearchAsync(string.IsNullOrWhiteSpace(Search) ? null : Search, 1, 200));
        Users.Clear(); foreach (var u in page?.Items ?? Array.Empty<AppUser>()) Users.Add(u);
    }
}
