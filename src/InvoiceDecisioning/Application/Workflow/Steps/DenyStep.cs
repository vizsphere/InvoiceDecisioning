using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>Step 6, when denied: nothing is paid. The audit step records why.</summary>
public sealed class DenyStep() : InvoiceStep("deny")
{
    protected override Task RunAsync(Invoice invoice, CancellationToken ct)
    {
        invoice.AddTrace(StepTexts.Denied);
        return Task.CompletedTask;
    }
}
