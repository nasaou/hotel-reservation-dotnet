using Hotel.Application.UseCases.Staff;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Wpf.ViewModels;

public class LoginViewModel : ViewModelBase
{
    private readonly IScopeRunner _run;
    private string _email = "admin@hotel.local", _error = "";
    public string Email { get => _email; set => Set(ref _email, value); }
    public string Error { get => _error; set => Set(ref _error, value); }
    public System.Windows.Input.ICommand LoginCommand { get; }
    public Action<bool>? Close { get; set; }
    public Func<string>? GetPassword { get; set; }     // the view hands the PasswordBox value over, never stores it

    public LoginViewModel(IScopeRunner run, FileLog log)
    {
        _run = run;
        LoginCommand = new RelayCommand(async () =>
        {
            var user = await _run.RunAsync(sp => sp.GetRequiredService<SignInStaff>().CallAsync(Email, GetPassword?.Invoke() ?? ""));
            if (user == null) { Error = "Wrong email or password."; log.Info("Failed login for " + Email); return; }
            log.Info("Login " + user.Email); Close?.Invoke(true);
        });
    }
}
