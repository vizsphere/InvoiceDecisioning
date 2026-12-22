using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>Step 3: can we trust the reading? If not, the invoice goes straight to a person.</summary>
public sealed class VerifyStep(RuleBook rules) : InvoiceStep("verify")
{
    protected override Task RunAsync(Invoice invoice, CancellationToken ct)
    {
        var confidence = invoice.Confidence;
        var floor = rules.Policy.ExtractionConfidenceFloor;

        Telemetry.ExtractionConfidence.Record(confidence.Overall,
            new KeyValuePair<string, object?>("source", invoice.Document.Source.ToString()));

        if (confidence.Overall >= floor)
        {
            invoice.AddTrace(StepTexts.ReadingTrusted(confidence.Overall));
        }
        else
        {
            invoice.Decide(rules.ReviewUnreadable(invoice));
            invoice.AddTrace(StepTexts.ReadingNotTrusted(confidence.Overall, floor, confidence.Notes.Take(2)));
        }
        return Task.CompletedTask;
    }
}
