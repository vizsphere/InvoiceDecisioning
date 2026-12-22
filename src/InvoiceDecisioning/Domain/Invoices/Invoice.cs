using System.Diagnostics;

namespace InvoiceDecisioning.Domain;

/// <summary>Where the decision sits in the audit log, and its fingerprint.</summary>
public sealed record AuditStamp(long Sequence, string Hash);

/// <summary>
/// One invoice, and everything we learn about it on the way to a decision. The workflow steps fill it
/// in, from top to bottom. The methods refuse a change that would be unsafe: for example, an invoice
/// that is not approved can't be marked as posted.
/// </summary>
public sealed class Invoice(InvoiceDocument document)
{
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly List<string> _trace = [];

    // ── What arrived ──
    public InvoiceDocument Document { get; } = document;
    public IReadOnlyList<string> SuspiciousText { get; private set; } = [];

    // ── What was read ──
    public InvoiceDetails Details { get; private set; } = InvoiceDetails.Empty;
    public ReadingConfidence Confidence { get; private set; } = ReadingConfidence.None;
    public string ReadBy { get; private set; } = "";

    // ── What the company's records say ──
    public CompanyMatch Match { get; private set; } = CompanyMatch.None;

    // ── What was decided ──
    public Outcome? Outcome { get; private set; }
    public string? PostingId { get; private set; }
    public string? ApprovalQueueId { get; private set; }
    public AuditStamp? AuditStamp { get; private set; }
    public TimeSpan TimeTaken { get; private set; }

    public bool IsApproved => Outcome?.Decision == Decision.Approve;
    public bool IsDenied => Outcome?.Decision == Decision.Deny;
    public bool IsSentToPerson => Outcome?.Decision == Decision.Route;

    /// <summary>A readable list of the steps taken, shown with the decision.</summary>
    public IReadOnlyList<string> Trace => _trace;

    public void AddTrace(string step) => _trace.Add(step);

    public void FlagSuspiciousText(IReadOnlyList<string> phrases) => SuspiciousText = phrases;

    public void RecordReading(InvoiceDetails details, ReadingConfidence confidence, string readBy)
    {
        EnsureNotDecided();
        Details = details;
        Confidence = confidence;
        ReadBy = readBy;
    }

    public void RecordMatch(CompanyMatch match)
    {
        EnsureNotDecided();
        Match = match;
    }

    public void Decide(Outcome outcome)
    {
        EnsureNotDecided();
        Outcome = outcome;
    }

    /// <summary>The payment system accepted the invoice.</summary>
    public void MarkPosted(string postingId)
    {
        EnsureCanBePosted();
        PostingId = postingId;
    }

    /// <summary>The payment system did not accept an approved invoice, so a person takes over.</summary>
    public void MarkPostingFailed(Finding reason)
    {
        EnsureCanBePosted();
        Outcome = Outcome.From([reason]);
    }

    public void MarkQueued(string approvalQueueId)
    {
        Require(IsSentToPerson, "only an invoice sent to a person can join the approval queue");
        ApprovalQueueId = approvalQueueId;
    }

    /// <summary>The last step: the decision is in the audit log.</summary>
    public void MarkAudited(AuditStamp stamp)
    {
        Require(Outcome is not null && AuditStamp is null, "only a decided invoice can be recorded, and only once");
        AuditStamp = stamp;
        TimeTaken = _clock.Elapsed;
    }

    public void EnsureCanBePosted() =>
        Require(IsApproved && PostingId is null, "only an approved invoice can be posted, and only once");

    private void EnsureNotDecided() => Require(Outcome is null, "it has already been decided");

    private void Require(bool allowed, string rule)
    {
        if (!allowed) throw new InvalidOperationException($"Invoice {Document.Id}: {rule}.");
    }
}
