using Microsoft.Extensions.Logging;

namespace InvoiceDecisioning.Application;

/// <summary>Writes one log line for a decision, if the smart filter thinks it is worth keeping.</summary>
public sealed class DecisionLogger(ILogger logger, SmartLogFilter filter)
{
    public void Log(DecisionResult result)
    {
        var verdict = filter.Judge(result);
        if (verdict.Choice != LogChoice.Write) return;

        var findings = LogRedactor.Redact(string.Join(" | ", result.Findings.Select(finding => $"{finding.RuleId} {finding.Message}")));
        var folded = verdict.FoldedBefore > 0 ? $", {verdict.FoldedBefore} similar folded" : "";

        logger.Log(verdict.Level,
            "Decision {Decision} for {DocumentId} vendor {VendorId} total {Total} confidence {Confidence:0.00} approver {Approver} audit #{AuditSeq} ({Reason}{Folded}) {Findings}",
            result.Decision, result.DocumentId, result.VendorId ?? "unknown", result.Details.Total, result.Confidence,
            result.Approver, result.AuditStamp.Sequence, verdict.Reason, folded, findings);
    }
}
