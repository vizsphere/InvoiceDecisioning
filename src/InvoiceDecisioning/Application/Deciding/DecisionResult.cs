using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>The answer for one invoice: a read-only copy of what callers need to show or check.</summary>
public sealed record DecisionResult(
    string DocumentId,
    Decision Decision,
    ApproverRole Approver,
    bool SecondApprover,
    IReadOnlyList<Finding> Findings,
    InvoiceDetails Details,
    double Confidence,
    string? VendorId,
    string? PostingId,
    string? ApprovalQueueId,
    AuditStamp AuditStamp,
    IReadOnlyList<string> Trace,
    double ElapsedMs)
{
    public static DecisionResult From(Invoice invoice)
    {
        if (invoice.Outcome is not { } outcome || invoice.AuditStamp is not { } stamp)
            throw new InvalidOperationException($"Invoice {invoice.Document.Id} has no recorded decision yet.");

        return new DecisionResult(
            invoice.Document.Id, outcome.Decision, outcome.Approver, outcome.SecondApprover, outcome.Findings,
            invoice.Details, invoice.Confidence.Overall, invoice.Match.Vendor.Vendor?.Id,
            invoice.PostingId, invoice.ApprovalQueueId, stamp, [.. invoice.Trace], invoice.TimeTaken.TotalMilliseconds);
    }
}
