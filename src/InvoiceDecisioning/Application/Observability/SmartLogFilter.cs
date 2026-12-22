using System.Security.Cryptography;
using System.Text;
using InvoiceDecisioning.Domain;
using Microsoft.Extensions.Logging;

namespace InvoiceDecisioning.Application;

public sealed record SmartLogOptions
{
    /// <summary>The share of routine approvals to log. Everything else of interest is always logged.</summary>
    public double ApprovalSampleRate { get; init; } = 0.10;

    /// <summary>An approval above this share of the automatic limit is always logged.</summary>
    public double NearLimitShare { get; init; } = 0.80;

    /// <summary>An approval with a reading confidence below this is always logged.</summary>
    public double LowConfidence { get; init; } = 0.95;

    /// <summary>The same warning is written once in this period, and then only counted.</summary>
    public TimeSpan RepeatWindow { get; init; } = TimeSpan.FromMinutes(10);
}

public enum LogChoice { Write, SampleOut, Fold }

public sealed record LogVerdict(LogChoice Choice, LogLevel Level, string Reason, int FoldedBefore = 0);

/// <summary>
/// Decides which decisions are worth a log line, so the important ones aren't buried at month-end:
/// problems are always kept, repeats of the same problem are counted instead of written again, and
/// only a sample of routine approvals is kept. Metrics and the audit log are never filtered.
/// </summary>
public sealed class SmartLogFilter(SmartLogOptions options, ApprovalPolicy policy)
{
    private readonly Dictionary<string, (DateTimeOffset WrittenAt, int Folded)> _recentProblems = [];

    public int Seen { get; private set; }
    public int Written { get; private set; }
    public int SampledOut { get; private set; }
    public int Folded { get; private set; }

    public LogVerdict Judge(DecisionResult result)
    {
        var verdict = result.Decision == Decision.Approve ? JudgeApproval(result) : JudgeProblem(result);

        Seen++;
        if (verdict.Choice == LogChoice.Write) Written++;
        if (verdict.Choice == LogChoice.SampleOut) SampledOut++;
        if (verdict.Choice == LogChoice.Fold) Folded++;
        return verdict;
    }

    private LogVerdict JudgeApproval(DecisionResult result)
    {
        if (result.Details.Total >= policy.AutoApproveLimit * (decimal)options.NearLimitShare)
            return Write("approval near the auto-approve limit");
        if (result.Confidence < options.LowConfidence)
            return Write("approval with lower reading confidence");
        if (InSample(result.DocumentId, options.ApprovalSampleRate))
            return Write($"routine approval, sampled at {options.ApprovalSampleRate:P0}");
        return new LogVerdict(LogChoice.SampleOut, LogLevel.Information, "routine approval, not in sample");

        static LogVerdict Write(string reason) => new(LogChoice.Write, LogLevel.Information, reason);
    }

    private LogVerdict JudgeProblem(DecisionResult result)
    {
        var rules = string.Join(",", result.Findings.Select(finding => finding.RuleId));
        var problem = $"{result.Decision}|{rules}|{result.VendorId ?? result.Details.Supplier}";
        var now = DateTimeOffset.UtcNow;

        var seenBefore = _recentProblems.TryGetValue(problem, out var recent);
        if (seenBefore && now - recent.WrittenAt < options.RepeatWindow)
        {
            _recentProblems[problem] = (recent.WrittenAt, recent.Folded + 1);
            return new LogVerdict(LogChoice.Fold, LogLevel.Warning, "same warning within the window");
        }

        _recentProblems[problem] = (now, 0);
        var level = result.Decision == Decision.Deny ? LogLevel.Warning : LogLevel.Information;
        return new LogVerdict(LogChoice.Write, level, "exception: always kept", recent.Folded);
    }

    /// <summary>Uses the document id instead of chance, so the same document is always in or always out.</summary>
    public static bool InSample(string documentId, double rate)
    {
        const uint buckets = 10_000;
        var bucket = BitConverter.ToUInt32(SHA256.HashData(Encoding.UTF8.GetBytes(documentId)), 0) % buckets;
        return bucket < rate * buckets;
    }
}
