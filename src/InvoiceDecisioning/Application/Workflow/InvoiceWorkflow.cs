using InvoiceDecisioning.Domain;
using Microsoft.Agents.AI.Workflows;

namespace InvoiceDecisioning.Application;

/// <summary>
/// The path an invoice takes, built with Microsoft Agent Framework:
///
///   ingest → extract → verify ─┬─→ match → policy ─┬─→ approve ─┬─→ audit
///                              │                   ├─→ deny ────┤
///                              │                   ├─→ route ───┘
///                              │                   │     ↑
///                              └── can't read it ──┼─────┤
///                                                  └─────┘ approve → route, if the payment system is down
///
/// There are no loops, so an invoice always reaches the end. Each run needs its own steps, so this
/// class and the steps are created fresh for every invoice (see ServiceSetup).
/// </summary>
public sealed class InvoiceWorkflow(
    IngestStep ingest,
    ExtractStep extract,
    VerifyStep verify,
    MatchStep match,
    PolicyStep policy,
    ApproveStep approve,
    DenyStep deny,
    RouteStep route,
    AuditStep audit)
{
    public async Task RunAsync(Invoice invoice, CancellationToken ct = default)
    {
        await using var run = await InProcessExecution.RunAsync(BuildGraph(), invoice, cancellationToken: ct);
        ThrowIfAStepFailed(run);
    }

    private Workflow BuildGraph() => new WorkflowBuilder(ingest)
        .AddEdge(ingest, extract)
        .AddEdge(extract, verify)
        .AddEdge<Invoice>(verify, match, invoice => invoice is { Outcome: null })
        .AddEdge<Invoice>(verify, route, invoice => invoice is { IsSentToPerson: true })
        .AddEdge(match, policy)
        .AddEdge<Invoice>(policy, approve, invoice => invoice is { IsApproved: true })
        .AddEdge<Invoice>(policy, deny, invoice => invoice is { IsDenied: true })
        .AddEdge<Invoice>(policy, route, invoice => invoice is { IsSentToPerson: true })
        .AddEdge<Invoice>(approve, audit, invoice => invoice is { IsApproved: true })
        .AddEdge<Invoice>(approve, route, invoice => invoice is { IsSentToPerson: true })
        .AddEdge(deny, audit)
        .AddEdge(route, audit)
        .WithOutputFrom(audit)
        .Build();

    private static void ThrowIfAStepFailed(Run run)
    {
        var failure = run.OutgoingEvents.OfType<ExecutorFailedEvent>().FirstOrDefault();
        if (failure is null) return;

        var cause = failure.Data as Exception;
        throw new InvalidOperationException($"Step '{failure.ExecutorId}' failed: {cause?.Message}", cause);
    }
}
