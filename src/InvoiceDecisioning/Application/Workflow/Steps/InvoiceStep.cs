using InvoiceDecisioning.Domain;
using Microsoft.Agents.AI.Workflows;

namespace InvoiceDecisioning.Application;

/// <summary>
/// The shared part of every step: it receives the invoice, does one job, and passes the invoice on.
/// </summary>
public abstract class InvoiceStep(string name) : Executor<Invoice, Invoice>(name)
{
    protected abstract Task RunAsync(Invoice invoice, CancellationToken ct);

    public override async ValueTask<Invoice> HandleAsync(Invoice invoice, IWorkflowContext context, CancellationToken ct = default)
    {
        await RunAsync(invoice, ct);
        return invoice;
    }
}
