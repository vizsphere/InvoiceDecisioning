using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.ConsoleApp;

/// <summary>The menu: pick an invoice, see the decision, repeat.</summary>
public sealed class InteractiveScreen(
    InvoiceDecider decider, IDocumentStore documents, IAuditLog auditLog, IApprovalQueue queue, ApprovalPolicy policy, LiveStatus status)
{
    private readonly IReadOnlyList<string> _samples = documents.List();

    public async Task<int> RunAsync(string modelName, Task modelIsLoaded)
    {
        ShowHeader(modelName);
        ShowMenu();

        while (true)
        {
            Screen.Write(ConsoleColor.Cyan, "> ");
            switch (Console.ReadLine()?.Trim())
            {
                case null or "exit" or "quit":
                    Screen.Detail("Goodbye.");
                    return 0;
                case "":
                    break;
                case "help":
                    ShowMenu();
                    break;
                case "queue":
                    ShowQueue();
                    break;
                case "audit":
                    Screen.ShowAudit(AuditReport.For(auditLog));
                    break;
                case var choice:
                    await DecideAsync(choice, modelIsLoaded);
                    break;
            }
        }
    }

    private async Task DecideAsync(string choice, Task modelIsLoaded)
    {
        if (FindPath(choice) is not { } path)
        {
            Screen.Detail("Type a number, a file path, 'queue', 'audit', 'help' or 'exit'.");
            return;
        }

        status.Report("converting the document");
        var document = await status.ShowWhileAsync(documents.LoadAsync(path));
        Screen.Detail("    " + document.Text.Trim().Replace("\n", "\n    "));

        await modelIsLoaded;
        Screen.ShowDecision(await status.ShowWhileAsync(decider.DecideAsync(document)));
    }

    private string? FindPath(string choice)
    {
        if (int.TryParse(choice, out var number) && number >= 1 && number <= _samples.Count) return _samples[number - 1];
        return File.Exists(choice) ? choice : null;
    }

    private void ShowHeader(string modelName)
    {
        var audit = AuditReport.For(auditLog);
        var website = policy.Website is null ? "" : $" · {policy.Website}";

        Screen.Title($"Invoice Decisioning Agent · {policy.Company}{website}");
        Screen.Detail($"Model: {modelName}");
        Screen.Detail($"Policy {policy.Version}: auto-approve up to £{policy.AutoApproveLimit:N0}; audit log: {audit.Location}");
        if (audit.ApprovalCount > 0)
            Screen.Detail($"{audit.ApprovalCount} earlier approval(s) in the audit log count as paid: deciding those invoices again shows a duplicate.");
    }

    private void ShowMenu()
    {
        Console.WriteLine("\nType a number to decide a sample invoice (deciding the same one twice shows the duplicate check):");
        for (var i = 0; i < _samples.Count; i++) Screen.Detail($"  {i + 1,2}. {Path.GetFileNameWithoutExtension(_samples[i])}");
        Screen.Detail("Also: a path to your own invoice (PDF, scan, HTML or text), 'queue' (waiting for people), 'audit' (verify the log), 'help', 'exit'.\n");
    }

    private void ShowQueue()
    {
        if (queue.Requests.Count == 0) Screen.Detail("The approval queue is empty.");

        foreach (var request in queue.Requests)
        {
            var second = request.SecondApprover ? " + second" : "";
            var rules = string.Join(", ", request.Findings.Select(finding => finding.RuleId));
            Screen.Line(ConsoleColor.Yellow, $"  {request.QueueId} {request.InvoiceNumber ?? request.DocumentId,-12} {request.Total,12:N2}  {request.Approver}{second}: {rules}");
        }
        Console.WriteLine();
    }
}
