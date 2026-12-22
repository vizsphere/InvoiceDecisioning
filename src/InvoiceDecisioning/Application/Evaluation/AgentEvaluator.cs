namespace InvoiceDecisioning.Application;

public sealed record Evaluation(IReadOnlyList<CaseResult> Results, Metrics Metrics);

/// <summary>A complete, separate copy of the application, so one test invoice can't affect the next.</summary>
public sealed record Sandbox(InvoiceDecider Decider, IAuditLog AuditLog);

public interface ISandboxFactory
{
    Sandbox Create();
}

/// <summary>Scores the agent: decides every reference invoice and compares the decisions with the correct answers.</summary>
public sealed class AgentEvaluator(ISandboxFactory sandboxes, IDocumentStore documents)
{
    /// <param name="repeat">How many times to decide each invoice, to see whether the answers stay the same.</param>
    /// <param name="onCaseDone">Called after each invoice, so progress can be shown.</param>
    public async Task<Evaluation> EvaluateAsync(ReferenceSet set, int repeat = 1, Action<CaseResult>? onCaseDone = null, CancellationToken ct = default)
    {
        var results = new List<CaseResult>();
        var auditChainValid = true;

        foreach (var referenceCase in set.Cases)
        {
            var document = await documents.LoadAsync(referenceCase.Document, ct);
            var runs = new List<DecisionResult>();
            for (var run = 0; run < Math.Max(1, repeat); run++)
            {
                var sandbox = sandboxes.Create();
                runs.Add(await sandbox.Decider.DecideAsync(document, ct));
                auditChainValid &= sandbox.AuditLog.Records.Count == 1 && sandbox.AuditLog.FindFirstBrokenRecord() is null;
            }

            var result = new CaseResult(referenceCase, runs);
            results.Add(result);
            onCaseDone?.Invoke(result);
        }

        return new Evaluation(results, Metrics.Calculate(results, auditChainValid));
    }
}
