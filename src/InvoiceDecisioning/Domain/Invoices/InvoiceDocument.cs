namespace InvoiceDecisioning.Domain;

/// <summary>Where a document came from. It decides how much effort the reading needs.</summary>
public enum DocumentSource
{
    /// <summary>Clean, structured data from another system.</summary>
    Feed,
    /// <summary>A digital PDF.</summary>
    Pdf,
    /// <summary>The text of an email.</summary>
    Email,
    /// <summary>A scan or photo, the hardest to read.</summary>
    Scan,
}

/// <summary>One document as it arrives, before anyone has read it.</summary>
public sealed record InvoiceDocument(string Id, string Text, DocumentSource Source)
{
    private const string SourceHeader = "Source:";

    /// <summary>True when there is nothing below the "Source:" line, for example because the file was damaged.</summary>
    public bool IsEmpty => string.IsNullOrWhiteSpace(Text.StartsWith(SourceHeader, StringComparison.OrdinalIgnoreCase) ? Text.Split('\n', 2).ElementAtOrDefault(1) : Text);

    /// <summary>The first line of a document can name its source, for example "Source: scan".</summary>
    public static InvoiceDocument FromText(string id, string text) =>
        new(id, text.Replace("\r\n", "\n"), SourceOf(text));

    private static DocumentSource SourceOf(string text)
    {
        var firstLine = text.Split('\n', 2)[0].Trim();
        if (!firstLine.StartsWith(SourceHeader, StringComparison.OrdinalIgnoreCase)) return DocumentSource.Pdf;

        var name = firstLine[SourceHeader.Length..].Trim();
        return Enum.TryParse<DocumentSource>(name, ignoreCase: true, out var source) ? source : DocumentSource.Pdf;
    }
}
