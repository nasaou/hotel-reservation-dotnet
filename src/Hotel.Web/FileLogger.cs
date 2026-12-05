using Microsoft.Extensions.Logging;

namespace Hotel.Web;

/// Minimal file logger (requirement: log files). Writes Warning+ from the framework and Information+ from our own code.
public sealed class FileLoggerProvider(string path) : ILoggerProvider
{
    private readonly object _lock = new();
    public ILogger CreateLogger(string category) => new FileLogger(category, path, _lock);
    public void Dispose() { }

    private sealed class FileLogger(string category, string path, object gate) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => level >= (category.StartsWith("Hotel") ? LogLevel.Information : LogLevel.Warning);
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? ex, Func<TState, Exception?, string> fmt)
        {
            if (!IsEnabled(level)) return;
            var line = $"{DateTime.UtcNow:O} {level,-11} {category} {fmt(state, ex)}{(ex == null ? "" : " :: " + ex.Message)}{Environment.NewLine}";
            lock (gate) File.AppendAllText(path, line);
        }
    }
}
