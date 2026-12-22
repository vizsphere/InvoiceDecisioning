using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>Updates the production metrics after each decision.</summary>
public static class DecisionMetrics
{
    public static void Record(DecisionResult result)
    {
        var decision = new KeyValuePair<string, object?>("decision", result.Decision.ToString());

        Telemetry.Decisions.Add(1, decision, new KeyValuePair<string, object?>("approver", result.Approver.ToString()));
        Telemetry.DecisionDuration.Record(result.ElapsedMs, decision);

        foreach (var finding in result.Findings)
            Telemetry.Findings.Add(1, new KeyValuePair<string, object?>("rule", finding.RuleId));

        if (result.Decision == Decision.Approve && result.Details.Total is { } total)
            Telemetry.AutoApprovedValue.Add((double)total);
    }
}
