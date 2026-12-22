using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>
/// Decides one invoice. This is the main class of the application, and the best place to start reading.
/// Each invoice gets a new workflow, because Agent Framework needs new steps for every run.
/// </summary>
public sealed class InvoiceDecider(Func<InvoiceWorkflow> createWorkflow, DecisionLogger logger)
{
    public async Task<DecisionResult> DecideAsync(InvoiceDocument document, CancellationToken ct = default)
    {
        var invoice = new Invoice(document);
        await createWorkflow().RunAsync(invoice, ct);

        var result = DecisionResult.From(invoice);
        DecisionMetrics.Record(result);
        logger.Log(result);
        return result;
    }
}
