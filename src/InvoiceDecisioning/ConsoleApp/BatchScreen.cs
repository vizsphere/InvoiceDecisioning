using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.ConsoleApp;

/// <summary>Decides every invoice in a folder and prints one line for each.</summary>
public sealed class BatchScreen(BatchDecider decider, IAuditLog auditLog, SmartLogFilter filter)
{
    public async Task<int> RunAsync(string folder, string modelName, string logFile)
    {
        Screen.Title($"Batch run · {modelName} · audit: {auditLog.Location}");

        var results = await decider.DecideAllAsync(Directory.EnumerateFiles(folder).Order());
        foreach (var result in results)
            Screen.Line(Screen.ColorOf(result.Decision), $"  {result.Decision,-7} {result.DocumentId,-40} {result.Details.Total,12:N2}  {Summary(result)}");

        Console.WriteLine();
        Screen.Text($"{results.Count} decided: {Count(Decision.Approve)} approved, {Count(Decision.Deny)} denied, {Count(Decision.Route)} sent to a person.");
        Screen.Detail($"Smart log filter: {filter.Seen} decisions, {filter.Written} log lines written, {filter.SampledOut} routine approvals sampled out, {filter.Folded} repeats folded.");
        Screen.Detail($"Logs: {logFile}");
        return 0;

        int Count(Decision decision) => results.Count(result => result.Decision == decision);
    }

    private static string Summary(DecisionResult result)
    {
        if (result.Findings.Count == 0) return "clean";

        var rules = string.Join(", ", result.Findings.Select(finding => finding.RuleId).Distinct());
        return result.Decision == Decision.Route ? $"{rules} → {result.Approver}" : rules;
    }
}
