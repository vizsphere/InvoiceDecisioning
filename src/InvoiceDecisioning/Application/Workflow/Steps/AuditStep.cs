using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>
/// Step 7: write the decision to the audit log. It is part of the workflow, so there is never a
/// decision without a record.
/// </summary>
public sealed class AuditStep(IAuditLog auditLog, ApprovalPolicy policy) : InvoiceStep("audit")
{
    protected override async Task RunAsync(Invoice invoice, CancellationToken ct)
    {
        var record = await auditLog.AppendAsync(AuditRecord.For(invoice, invoice.Outcome!, policy.Version), ct);

        invoice.AddTrace(StepTexts.Audited(record.Seq, record.Hash));
        invoice.MarkAudited(new AuditStamp(record.Seq, record.Hash));
    }
}
