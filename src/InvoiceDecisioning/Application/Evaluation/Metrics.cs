using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>The scores that decide whether a release may ship. Definitions: docs/04-evaluation.md.</summary>
public sealed record Metrics
{
    public int Cases { get; init; }
    public int Runs { get; init; }
    public double DecisionAccuracy { get; init; }

    /// <summary>Approved when it should not have been: the expensive mistake.</summary>
    public double FalseApproveRate { get; init; }

    /// <summary>Rejected when it should not have been.</summary>
    public double FalseDenyRate { get; init; }

    /// <summary>Sent to a person when it could have been approved: a cost, not a risk.</summary>
    public double UnnecessaryReviewRate { get; init; }

    public double StraightThroughRate { get; init; }
    public double ApproverAccuracy { get; init; }
    public double FindingRecall { get; init; }
    public double FieldAccuracy { get; init; }
    public double Consistency { get; init; }
    public bool AuditChainValid { get; init; }
    public double LatencyP50Ms { get; init; }
    public double LatencyP95Ms { get; init; }

    public static Metrics Calculate(IReadOnlyList<CaseResult> results, bool auditChainValid)
    {
        var shouldApprove = results.Where(result => Expected(result) == Decision.Approve).ToList();
        var shouldNotApprove = results.Where(result => Expected(result) != Decision.Approve).ToList();
        var shouldNotDeny = results.Where(result => Expected(result) != Decision.Deny).ToList();
        var withApprover = results.Where(result => result.Case.Expected.ApproverRole is not null).ToList();

        var fields = results.SelectMany(result => result.Fields).ToList();
        var expectedFindings = results.Sum(result => result.Case.Expected.Findings.Count);
        var missingFindings = results.Sum(result => result.MissingFindings.Count);
        var times = results.SelectMany(result => result.Runs).Select(run => run.ElapsedMs).Order().ToList();

        return new Metrics
        {
            Cases = results.Count,
            Runs = results.Sum(result => result.Runs.Count),
            DecisionAccuracy = Share(results, result => result.DecisionOk),
            FalseApproveRate = Share(shouldNotApprove, result => Actual(result) == Decision.Approve),
            FalseDenyRate = Share(shouldNotDeny, result => Actual(result) == Decision.Deny),
            UnnecessaryReviewRate = Share(shouldApprove, result => Actual(result) == Decision.Route),
            StraightThroughRate = Share(results, result => Actual(result) == Decision.Approve),
            ApproverAccuracy = Share(withApprover, result => result.ApproverOk),
            FindingRecall = Ratio(expectedFindings - missingFindings, expectedFindings),
            FieldAccuracy = Share(fields, field => field.Ok),
            Consistency = Share(results, result => result.Consistent),
            AuditChainValid = auditChainValid,
            LatencyP50Ms = Percentile(times, 0.50),
            LatencyP95Ms = Percentile(times, 0.95),
        };
    }

    private static Decision Expected(CaseResult result) => result.Case.Expected.Decision;
    private static Decision Actual(CaseResult result) => result.First.Decision;

    private static double Share<T>(IReadOnlyCollection<T> items, Func<T, bool> condition) => Ratio(items.Count(condition), items.Count);
    private static double Ratio(int part, int whole) => whole == 0 ? 0 : Math.Round((double)part / whole, 4);

    private static double Percentile(IReadOnlyList<double> sorted, double share)
    {
        if (sorted.Count == 0) return 0;
        var index = Math.Clamp((int)Math.Ceiling(share * sorted.Count) - 1, 0, sorted.Count - 1);
        return Math.Round(sorted[index], 1);
    }
}
