using System.Text;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>
/// Turns any incoming file into the plain text that the rest of the application works with.
/// A text file is used as it is. A PDF, a scan or a web page is converted first.
/// </summary>
public sealed class DocumentImporter(IDocumentConverter converter)
{
    private static readonly string[] Pictures = [".png", ".jpg", ".jpeg", ".tif", ".tiff", ".bmp"];

    public async Task<InvoiceDocument> ImportAsync(string fileName, byte[] content, CancellationToken ct = default)
    {
        var id = Path.GetFileNameWithoutExtension(fileName);
        if (Path.GetExtension(fileName).Equals(".txt", StringComparison.OrdinalIgnoreCase))
            return InvoiceDocument.FromText(id, Encoding.UTF8.GetString(content));

        // A file that can't be converted gives an empty text. Its details are then missing, so a person gets it.
        var markdown = await converter.ToMarkdownAsync(fileName, content, ct);
        var source = SourceOf(fileName, content).ToString().ToLowerInvariant();
        return InvoiceDocument.FromText(id, $"Source: {source}\n{MarkdownToText.Convert(markdown)}\n");
    }

    private static DocumentSource SourceOf(string fileName, byte[] content)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension is ".html" or ".htm") return DocumentSource.Email;
        if (Pictures.Contains(extension)) return DocumentSource.Scan;
        return ContainsFonts(content) ? DocumentSource.Pdf : DocumentSource.Scan;
    }

    /// <summary>A scanned PDF is only a picture, so it has no fonts. When in doubt, we treat a file as a scan.</summary>
    private static bool ContainsFonts(byte[] pdf) => pdf.AsSpan().IndexOf("/Font"u8) >= 0;
}
