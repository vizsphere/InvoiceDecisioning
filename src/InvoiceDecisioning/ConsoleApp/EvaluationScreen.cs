using InvoiceDecisioning.Application;
using InvoiceDecisioning.Infrastructure;

namespace InvoiceDecisioning.ConsoleApp;

/// <summary>Scores the agent and says whether it may be released.</summary>
public sealed class EvaluationScreen(AgentEvaluator evaluator, DataFiles data, EvaluationFiles files)
{
    public async Task<int> RunAsync(string modelName, int repeat)
    {
        var set = data.LoadReferenceSet();
        Screen.Title($"Evaluating {set.Name} v{set.Version}: {set.Cases.Count} cases × {repeat} run(s)");
        Screen.Detail($"Model: {modelName}\n");

        var evaluation = await evaluator.EvaluateAsync(set, repeat, ShowCase);
        ShowMetrics(evaluation.Metrics);

        var failures = data.LoadReleaseGates().FindFailures(evaluation.Metrics);
        Screen.Detail($"\nReport: {files.SaveReport(modelName, set, evaluation, failures)}");
        return ShowVerdict(failures);
    }

    private static void ShowCase(CaseResult result)
    {
        var ok = result.DecisionOk && result.ApproverOk && result.MissingFindings.Count == 0;
        var line = $"  {(ok ? "✓" : "✗")} {result.Case.Id} {result.Case.Document,-42} expected {result.Case.Expected.Decision,-7} got {result.First.Decision,-7}";
        if (!result.ApproverOk) line += $" approver {result.First.Approver}";
        if (result.MissingFindings.Count > 0) line += $" missing {string.Join(",", result.MissingFindings)}";
        if (!result.Consistent) line += " (inconsistent)";

        Screen.Line(ok ? ConsoleColor.Green : ConsoleColor.Red, line);
    }

    private static void ShowMetrics(Metrics m)
    {
        Console.WriteLine();
        Screen.Title("Metrics");
        Screen.Text($"  decision accuracy      {m.DecisionAccuracy,7:P1}    straight-through  {m.StraightThroughRate,7:P1}");
        Screen.Text($"  false-approve rate     {m.FalseApproveRate,7:P1}    false-deny        {m.FalseDenyRate,7:P1}");
        Screen.Text($"  unnecessary reviews    {m.UnnecessaryReviewRate,7:P1}    approver accuracy {m.ApproverAccuracy,7:P1}");
        Screen.Text($"  finding recall         {m.FindingRecall,7:P1}    field accuracy    {m.FieldAccuracy,7:P1}");
        Screen.Text($"  consistency            {m.Consistency,7:P1}    audit chain       {(m.AuditChainValid ? "valid" : "BROKEN"),7}");
        Screen.Text($"  latency p50 / p95      {m.LatencyP50Ms} ms / {m.LatencyP95Ms} ms");
    }

    private static int ShowVerdict(IReadOnlyList<string> failures)
    {
        Console.WriteLine();
        foreach (var failure in failures) Screen.Problem($"Gate failed: {failure}");
        if (failures.Count > 0) return 1;

        Screen.Good("All release gates passed.");
        return 0;
    }
}
