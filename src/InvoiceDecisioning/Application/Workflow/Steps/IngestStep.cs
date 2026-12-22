using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>Step 1: look for text that tries to influence the decision.</summary>
public sealed class IngestStep() : InvoiceStep("ingest")
{
    protected override Task RunAsync(Invoice invoice, CancellationToken ct)
    {
        var document = invoice.Document;
        invoice.FlagSuspiciousText(SuspiciousTextFinder.Find(document.Text));

        invoice.AddTrace(StepTexts.Ingested(document, suspicious: invoice.SuspiciousText.Count > 0));
        return Task.CompletedTask;
    }
}
