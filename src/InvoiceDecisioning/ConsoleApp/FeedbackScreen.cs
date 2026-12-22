using InvoiceDecisioning.Application;
using InvoiceDecisioning.Infrastructure;

namespace InvoiceDecisioning.ConsoleApp;

/// <summary>Shows where people disagreed with the agent, and saves those cases for labelling.</summary>
public sealed class FeedbackScreen(EvaluationFiles files)
{
    public int Run(string path)
    {
        var summary = FeedbackSummary.From(DataFiles.LoadVerdicts(path));

        Screen.Title($"{summary.Total} human verdicts");
        foreach (var (kind, count) in summary.ByKind.OrderByDescending(item => item.Value))
            Screen.Line(kind == HumanVerdict.FalseApprove ? ConsoleColor.Red : ConsoleColor.Gray, $"  {kind,-20} {count}");

        foreach (var verdict in summary.Disagreements)
            Screen.Detail($"  · {verdict.DocumentId}: agent {verdict.AgentDecision}, person {verdict.HumanDecision}: {verdict.Reason}");

        Screen.Text($"\nCandidate test cases for labelling: {files.SaveCandidateCases(summary)}");
        if (summary.ByKind.ContainsKey(HumanVerdict.FalseApprove))
            Screen.Problem("A false approve was reported: treat it as an incident, and hold any widening of automation until the new case passes.");
        return 0;
    }
}
