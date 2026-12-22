using System.Diagnostics;
using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.ConsoleApp;

/// <summary>Everything that is printed in more than one place.</summary>
public static class Screen
{
    public static void Title(string text) => Line(ConsoleColor.White, text);
    public static void Text(string text) => Line(ConsoleColor.Gray, text);
    public static void Detail(string text) => Line(ConsoleColor.DarkGray, text);
    public static void Good(string text) => Line(ConsoleColor.Green, text);
    public static void Problem(string text) => Line(ConsoleColor.Red, text);

    public static void Line(ConsoleColor color, string text)
    {
        Write(color, text);
        Console.WriteLine();
    }

    public static void Write(ConsoleColor color, string text)
    {
        Console.ForegroundColor = color;
        Console.Write(text);
        Console.ResetColor();
    }

    public static ConsoleColor ColorOf(Decision decision) => decision switch
    {
        Decision.Approve => ConsoleColor.Green,
        Decision.Deny => ConsoleColor.Red,
        _ => ConsoleColor.Yellow,
    };

    public static void ShowDecision(DecisionResult result)
    {
        var explanation = result.Decision switch
        {
            Decision.Approve => StepTexts.FinalApproved(result.PostingId),
            Decision.Deny => StepTexts.FinalDenied,
            _ => StepTexts.FinalSentToPerson(result.Approver, result.SecondApprover, result.ApprovalQueueId),
        };

        Line(ColorOf(result.Decision), $"\nDecision: {result.Decision.ToString().ToUpperInvariant()}: {explanation}");
        foreach (var finding in result.Findings) Text($"  {finding.RuleId} {finding.Rule}: {finding.Message}");

        var details = result.Details;
        Detail($"  Read:  {details.Supplier} · {details.InvoiceNumber} · {details.Currency} {details.Total:N2} · confidence {result.Confidence:0.00}");
        Detail($"  Trace: {string.Join("  →  ", result.Trace)}");
        Detail($"  {result.ElapsedMs:N0} ms\n");
    }

    public static void ShowAudit(AuditReport report)
    {
        if (report.IsValid)
            Good($"Audit log verified: {report.RecordCount} records, every fingerprint matches ({report.Location}).");
        else
            Problem($"Audit log BROKEN at record #{report.FirstBrokenRecord}: it was changed after it was written ({report.Location}).");

        foreach (var record in report.Latest)
            Detail($"  #{record.Seq} {record.Timestamp:yyyy-MM-dd HH:mm} {record.DocumentId,-38} {record.Decision,-7} by {record.DecidedBy,-30} {record.Hash[..12]}…");
        Console.WriteLine();
    }
}

/// <summary>
/// One line that shows the current step and the seconds passed, so a slow local model never looks
/// frozen. The workflow steps report to it through IProgress.
/// </summary>
public sealed class LiveStatus : IProgress<string>
{
    private volatile string _step = "starting";

    public void Report(string step) => _step = step;

    public async Task<T> ShowWhileAsync<T>(Task<T> work)
    {
        if (Console.IsOutputRedirected) return await work;

        const string spinner = @"|/-\";
        var width = Math.Max(Console.WindowWidth - 1, 20);
        var clock = Stopwatch.StartNew();

        for (var tick = 0; !work.IsCompleted; tick++)
        {
            var line = $"  {spinner[tick % spinner.Length]} {_step}... {clock.Elapsed.TotalSeconds:0}s";
            Screen.Write(ConsoleColor.DarkGray, "\r" + line.PadRight(width)[..width]);
            await Task.WhenAny(work, Task.Delay(250));
        }

        Console.Write("\r" + new string(' ', width) + "\r");
        return await work;
    }
}
