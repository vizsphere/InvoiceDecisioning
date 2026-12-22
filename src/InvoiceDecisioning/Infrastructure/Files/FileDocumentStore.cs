using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Infrastructure;

/// <summary>Documents stored in one folder. Anything that isn't a text file is converted while loading.</summary>
public sealed class FileDocumentStore(string folder, DocumentImporter importer) : IDocumentStore
{
    public IReadOnlyList<string> List() => Directory.EnumerateFiles(folder).Order().ToList();

    /// <summary>Accepts a file name from the folder, or a path to any file.</summary>
    public async Task<InvoiceDocument> LoadAsync(string nameOrPath, CancellationToken ct = default)
    {
        var inFolder = Path.Combine(folder, nameOrPath);
        var path = File.Exists(inFolder) ? inFolder : nameOrPath;
        return await importer.ImportAsync(path, await File.ReadAllBytesAsync(path, ct), ct);
    }
}
