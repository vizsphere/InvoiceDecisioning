using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>Loads documents by name or path.</summary>
public interface IDocumentStore
{
    IReadOnlyList<string> List();
    Task<InvoiceDocument> LoadAsync(string nameOrPath, CancellationToken ct = default);
}

/// <summary>Turns a PDF, a scan or a web page into Markdown, which keeps the tables.</summary>
public interface IDocumentConverter
{
    string Name { get; }

    /// <summary>Returns an empty text when the file can't be read, for example because it is damaged.</summary>
    Task<string> ToMarkdownAsync(string fileName, byte[] content, CancellationToken ct = default);
}

/// <summary>The converter itself isn't working. This is our problem, not the document's, so nothing is decided.</summary>
public sealed class ConverterUnavailableException(string message, Exception inner) : Exception(message, inner);
