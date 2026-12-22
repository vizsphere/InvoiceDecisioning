namespace InvoiceDecisioning.Infrastructure;

/// <summary>Where the lines of the audit log are kept. There is no way to update or delete a line.</summary>
public interface IAuditStorage
{
    string Location { get; }
    Task<IReadOnlyList<string>> ReadLinesAsync(CancellationToken ct = default);
    Task AppendLineAsync(string line, CancellationToken ct = default);
}

/// <summary>For tests and evaluations.</summary>
public sealed class InMemoryAuditStorage : IAuditStorage
{
    private readonly List<string> _lines = [];

    public string Location => "in memory";

    public Task<IReadOnlyList<string>> ReadLinesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<string>>([.. _lines]);

    public Task AppendLineAsync(string line, CancellationToken ct = default)
    {
        _lines.Add(line);
        return Task.CompletedTask;
    }
}

/// <summary>One line per decision in a text file.</summary>
public sealed class FileAuditStorage(string path) : IAuditStorage
{
    public string Location => Path.GetFullPath(path);

    public async Task<IReadOnlyList<string>> ReadLinesAsync(CancellationToken ct = default) =>
        File.Exists(path) ? await File.ReadAllLinesAsync(path, ct) : [];

    public async Task AppendLineAsync(string line, CancellationToken ct = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Location)!);
        await File.AppendAllTextAsync(path, line + "\n", ct);
    }
}
