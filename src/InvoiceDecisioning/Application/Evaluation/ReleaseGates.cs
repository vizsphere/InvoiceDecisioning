namespace InvoiceDecisioning.Application;

/// <summary>The pass marks for a release (data/eval/gates.json).</summary>
public sealed record ReleaseGates(
    double MaxFalseApproveRate,
    double MaxFalseDenyRate,
    double MaxUnnecessaryReviewRate,
    double MinDecisionAccuracy,
    double MinFieldAccuracy,
    double MinConsistency,
    bool RequireAuditChainValid)
{
    /// <summary>Returns every pass mark that was missed. An empty list means the release may ship.</summary>
    public IReadOnlyList<string> FindFailures(Metrics metrics)
    {
        var failures = new List<string>();
        AtMost("false-approve rate", metrics.FalseApproveRate, MaxFalseApproveRate);
        AtMost("false-deny rate", metrics.FalseDenyRate, MaxFalseDenyRate);
        AtMost("unnecessary-review rate", metrics.UnnecessaryReviewRate, MaxUnnecessaryReviewRate);
        AtLeast("decision accuracy", metrics.DecisionAccuracy, MinDecisionAccuracy);
        AtLeast("field accuracy", metrics.FieldAccuracy, MinFieldAccuracy);
        AtLeast("consistency", metrics.Consistency, MinConsistency);
        if (RequireAuditChainValid && !metrics.AuditChainValid) failures.Add("audit chain did not verify");
        return failures;

        void AtMost(string name, double value, double limit)
        {
            if (value > limit) failures.Add($"{name} {value:P1} > {limit:P1}");
        }

        void AtLeast(string name, double value, double limit)
        {
            if (value < limit) failures.Add($"{name} {value:P1} < {limit:P1}");
        }
    }
}
