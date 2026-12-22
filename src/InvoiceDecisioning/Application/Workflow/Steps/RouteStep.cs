using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>Step 6, when a person must decide: add the invoice, with every finding, to the approval queue.</summary>
public sealed class RouteStep(IApprovalQueue queue) : InvoiceStep("route")
{
    protected override Task RunAsync(Invoice invoice, CancellationToken ct)
    {
        var queueId = queue.Add(invoice);
        invoice.MarkQueued(queueId);
        invoice.AddTrace(StepTexts.Queued(queueId, invoice.Outcome!));
        return Task.CompletedTask;
    }
}
