using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Wpf.ViewModels;

public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Raise([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name)); return true;
    }
}

public class RelayCommand(Func<Task> run, Func<bool>? canRun = null) : ICommand
{
    public event EventHandler? CanExecuteChanged { add => CommandManager.RequerySuggested += value; remove => CommandManager.RequerySuggested -= value; }
    public bool CanExecute(object? p) => canRun?.Invoke() ?? true;
    public async void Execute(object? p) => await run();
}

/// Appends lines to app.log (requirement: log files).
public class FileLog(string path)
{
    private readonly object _l = new();
    public void Info(string m) => Write("INFO ", m);
    public void Error(Exception e, string m) => Write("ERROR", m + " :: " + e.Message);
    private void Write(string lvl, string m) { lock (_l) System.IO.File.AppendAllText(path, $"{DateTime.UtcNow:O} {lvl} {m}{Environment.NewLine}"); }
}

public interface IDialogs
{
    void Info(string message);
    void Error(string message);
    string? SaveFile(string filter, string defaultName);
    string? OpenFile(string filter);
}

public class Dialogs : IDialogs
{
    public void Info(string m) => MessageBox.Show(m, "Hotel", MessageBoxButton.OK, MessageBoxImage.Information);
    public void Error(string m) => MessageBox.Show(m, "Hotel", MessageBoxButton.OK, MessageBoxImage.Warning);
    public string? SaveFile(string filter, string name) { var d = new Microsoft.Win32.SaveFileDialog { Filter = filter, FileName = name }; return d.ShowDialog() == true ? d.FileName : null; }
    public string? OpenFile(string filter) { var d = new Microsoft.Win32.OpenFileDialog { Filter = filter }; return d.ShowDialog() == true ? d.FileName : null; }
}

/// Every button click runs in its own DI scope (fresh DbContext), and errors are shown, not crashed on.
public interface IScopeRunner
{
    Task<T?> RunAsync<T>(Func<IServiceProvider, Task<T>> work);
    Task<bool> RunAsync(Func<IServiceProvider, Task> work);
}

public class ScopeRunner(IServiceProvider root, IDialogs dialogs, FileLog log) : IScopeRunner
{
    public async Task<T?> RunAsync<T>(Func<IServiceProvider, Task<T>> work)
    {
        try { using var s = root.CreateScope(); return await work(s.ServiceProvider); }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException)
        { log.Info("Rejected: " + e.Message); dialogs.Error(e.Message); return default; }
        catch (Exception e) { log.Error(e, "Unexpected"); dialogs.Error("Unexpected error, see app.log."); return default; }
    }
    public async Task<bool> RunAsync(Func<IServiceProvider, Task> work)
        => await RunAsync<bool>(async sp => { await work(sp); return true; });
}
