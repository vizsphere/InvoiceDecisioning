using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace InvoiceDecisioning.Infrastructure;

/// <summary>Writes each log entry as one line of JSON, so logs are easy to read and search.</summary>
public sealed class FileLoggerProvider(string path) : ILoggerProvider
{
    private readonly Lock _oneAtATime = new();

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    public void Dispose() { }

    private void Write(string line)
    {
        lock (_oneAtATime)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.AppendAllText(path, line + "\n");
        }
    }

    private sealed class FileLogger(FileLoggerProvider provider, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel level) => level >= LogLevel.Information;

        public void Log<TState>(LogLevel level, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(level)) return;

            var values = state as IEnumerable<KeyValuePair<string, object?>> ?? [];
            provider.Write(JsonSerializer.Serialize(new
            {
                ts = DateTimeOffset.UtcNow,
                level = level.ToString(),
                category,
                message = formatter(state, exception),
                properties = values.Where(value => value.Key != "{OriginalFormat}").ToDictionary(value => value.Key, value => value.Value?.ToString()),
                exception = exception?.Message,
            }));
        }
    }
}
