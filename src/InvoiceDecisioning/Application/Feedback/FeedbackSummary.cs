using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>One person's verdict on a decision the agent made.</summary>
public sealed record HumanVerdict(string DocumentId, string? Vendor, Decision AgentDecision, Decision HumanDecision,
    string Reason, string Reviewer, DateTimeOffset At)
{
    public const string FalseApprove = "false-approve";
    public const string Agreed = "agreed";

    public string Kind => (AgentDecision, HumanDecision) switch
    {
        var (agent, human) when agent == human => Agreed,
        (Decision.Approve, _) => FalseApprove,
        (Decision.Deny, Decision.Approve) => "false-deny",
        (Decision.Route, Decision.Approve) => "unnecessary-review",
        _ => "other",
    };
}

/// <summary>Where people agreed and disagreed. Disagreements become test cases once a person has labelled them.</summary>
public sealed record FeedbackSummary(int Total, IReadOnlyDictionary<string, int> ByKind, IReadOnlyList<HumanVerdict> Disagreements)
{
    public static FeedbackSummary From(IReadOnlyList<HumanVerdict> verdicts)
    {
        foreach (var verdict in verdicts)
            Telemetry.Overrides.Add(1, new KeyValuePair<string, object?>("kind", verdict.Kind));

        return new FeedbackSummary(
            verdicts.Count,
            verdicts.GroupBy(verdict => verdict.Kind).ToDictionary(group => group.Key, group => group.Count()),
            verdicts.Where(verdict => verdict.Kind != HumanVerdict.Agreed).ToList());
    }
}
