using System.Text;
using System.Text.Json;
using InvoiceDecisioning.Application;

namespace InvoiceDecisioning.Infrastructure;

/// <summary>Writes the files in the eval-results folder.</summary>
public sealed class EvaluationFiles(string folder = "eval-results")
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public string SaveReport(string modelName, ReferenceSet set, Evaluation evaluation, IReadOnlyList<string> failures) =>
        Write($"report-{TimeStamp()}.md", ToMarkdown(modelName, set, evaluation, failures));

    /// <summary>Saves the disagreements as unlabelled test cases. A person completes them before they are used.</summary>
    public string SaveCandidateCases(FeedbackSummary summary)
    {
        var cases = summary.Disagreements.Select((verdict, index) => new
        {
            id = $"NEW-{index + 1:00}",
            document = $"<attach {verdict.DocumentId}>",
            tags = new[] { "from-override", verdict.Kind },
            expected = new { decision = verdict.HumanDecision.ToString(), findings = Array.Empty<string>(), fields = new { } },
            why = verdict.Reason,
            status = "needs labelling",
        });
        return Write($"candidates-{TimeStamp()}.json", JsonSerializer.Serialize(new { source = "overrides", cases }, Json));
    }

    private string Write(string name, string content)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, name);
        File.WriteAllText(path, content);
        return path;
    }

    private static string TimeStamp() => DateTimeOffset.UtcNow.ToString("yyyyMMdd-HHmmss");

    private static string ToMarkdown(string modelName, ReferenceSet set, Evaluation evaluation, IReadOnlyList<string> failures)
    {
        var metrics = evaluation.Metrics;
        var gates = failures.Count == 0 ? "**All release gates passed.**" : $"**Gates failed:** {string.Join("; ", failures)}";

        var report = new StringBuilder($"""
            # Evaluation report: {set.Name} v{set.Version}

            Model: {modelName}
            Run at: {DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm} UTC, {metrics.Cases} cases, {metrics.Runs} runs

            {gates}

            | Metric | Value |
            |---|---|
            | Decision accuracy | {metrics.DecisionAccuracy:P1} |
            | False-approve rate | {metrics.FalseApproveRate:P1} |
            | False-deny rate | {metrics.FalseDenyRate:P1} |
            | Unnecessary-review rate | {metrics.UnnecessaryReviewRate:P1} |
            | Straight-through rate | {metrics.StraightThroughRate:P1} |
            | Approver accuracy | {metrics.ApproverAccuracy:P1} |
            | Finding recall | {metrics.FindingRecall:P1} |
            | Field accuracy | {metrics.FieldAccuracy:P1} |
            | Consistency | {metrics.Consistency:P1} |
            | Audit chain valid | {(metrics.AuditChainValid ? "yes" : "NO")} |
            | Latency p50 / p95 | {metrics.LatencyP50Ms} ms / {metrics.LatencyP95Ms} ms |

            ## Cases

            | Case | Tags | Expected | Actual | Notes |
            |---|---|---|---|---|

            """);

        foreach (var result in evaluation.Results)
            report.AppendLine(
                $"| {result.Case.Id} {(result.DecisionOk ? "✓" : "✗")} | {string.Join(", ", result.Case.Tags)} " +
                $"| {result.Case.Expected.Decision} | {result.First.Decision} | {string.Join("; ", NotesFor(result))} |");

        return report.ToString();
    }

    private static IEnumerable<string> NotesFor(CaseResult result)
    {
        if (!result.ApproverOk) yield return $"approver {result.First.Approver}";
        if (result.MissingFindings.Count > 0) yield return $"missing {string.Join(",", result.MissingFindings)}";
        foreach (var field in result.Fields.Where(field => !field.Ok)) yield return $"{field.Field}: {field.Actual} (expected {field.Expected})";
        if (!result.Consistent) yield return "inconsistent across runs";
    }
}
