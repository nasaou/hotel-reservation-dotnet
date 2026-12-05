using System.Collections.ObjectModel;
using Hotel.Application;
using Hotel.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Wpf.ViewModels;

public class ClientsViewModel : ViewModelBase
{
    private readonly IScopeRunner _run;
    private string _search = "", _email = "", _name = "", _phone = ""; private Client? _sel;
    public ObservableCollection<Client> Clients { get; } = new();
    public string Search { get => _search; set => Set(ref _search, value); }
    public string Email { get => _email; set => Set(ref _email, value); }
    public string FullName { get => _name; set => Set(ref _name, value); }
    public string Phone { get => _phone; set => Set(ref _phone, value); }
    public Client? Selected { get => _sel; set { if (Set(ref _sel, value) && value != null) { FullName = value.FullName; Phone = value.Phone; Email = value.Email; } } }
    public System.Windows.Input.ICommand SearchCommand { get; }
    public System.Windows.Input.ICommand AddCommand { get; }
    public System.Windows.Input.ICommand UpdateCommand { get; }
    public System.Windows.Input.ICommand DeleteCommand { get; }

    public ClientsViewModel(IScopeRunner run)
    {
        _run = run;
        SearchCommand = new RelayCommand(Load);
        AddCommand = new RelayCommand(async () =>
        {
            if (await _run.RunAsync(sp => sp.GetRequiredService<ClientAdminService>().CreateAsync(Email, FullName, Phone)) != null)
            { Email = FullName = Phone = ""; await Load(); }
        });
        UpdateCommand = new RelayCommand(async () =>
        {
            if (Selected == null) return; var id = Selected.Id;
            if (await _run.RunAsync(sp => sp.GetRequiredService<ClientAdminService>().UpdateAsync(id, FullName, Phone))) await Load();
        }, () => Selected != null);
        DeleteCommand = new RelayCommand(async () =>
        {
            if (Selected == null) return; var id = Selected.Id;
            if (await _run.RunAsync(sp => sp.GetRequiredService<ClientAdminService>().DeleteAsync(id))) await Load();
        }, () => Selected != null);
    }

    public async Task Load()
    {
        var page = await _run.RunAsync(sp => sp.GetRequiredService<ClientAdminService>().SearchAsync(string.IsNullOrWhiteSpace(Search) ? null : Search, 1, 200));
        Clients.Clear(); foreach (var c in page?.Items ?? Array.Empty<Client>()) Clients.Add(c);
    }
}
