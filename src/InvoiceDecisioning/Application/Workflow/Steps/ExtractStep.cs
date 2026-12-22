using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>Step 2: copy the invoice into the fixed form. This is the main job of the AI model.</summary>
public sealed class ExtractStep(DocumentReader reader, IProgress<string> progress) : InvoiceStep("extract")
{
    protected override async Task RunAsync(Invoice invoice, CancellationToken ct)
    {
        var document = invoice.Document;
        progress.Report(document.Source == DocumentSource.Feed
            ? StepTexts.ReadingFeed
            : StepTexts.ReadingWith(reader.ModelName));

        var reading = await reader.ReadAsync(document, ct);
        var confidence = ConfidenceScorer.Score(reading.First, reading.Second, document.Text);
        invoice.RecordReading(reading.First, confidence, reading.ReadBy);

        invoice.AddTrace(StepTexts.Extracted(reading.ReadBy, crossChecked: reading.Second is not null));
    }
}
