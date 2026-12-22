using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>The main reading, and a second one to compare it with (not needed for clean feeds).</summary>
public sealed record Reading(InvoiceDetails First, InvoiceDetails? Second, string ReadBy);

/// <summary>
/// Chooses who reads a document. Clean feeds go to the parser. Everything else goes to the AI model,
/// and the parser reads it too, because two readings that disagree are a good warning sign.
/// </summary>
public sealed class DocumentReader(IInvoiceReader model)
{
    private readonly LayoutParser _parser = new();

    public string ModelName => model.Name;

    public async Task<Reading> ReadAsync(InvoiceDocument document, CancellationToken ct = default)
    {
        // Given an empty page, an AI model may invent an invoice. So it never sees one.
        if (document.IsEmpty)
            return new Reading(InvoiceDetails.Empty, null, StepTexts.NothingToRead);

        var parsed = await _parser.ReadAsync(document, ct);
        if (document.Source == DocumentSource.Feed)
            return new Reading(parsed, null, StepTexts.ReadByParser);

        return new Reading(await model.ReadAsync(document, ct), parsed, model.Name);
    }
}
