using System.Text.Json.Serialization;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>The permanent record of every decision. Records can be added but never changed.</summary>
public interface IAuditLog
{
    string Location { get; }
    IReadOnlyList<AuditRecord> Records { get; }
    Task<AuditRecord> AppendAsync(AuditRecord record, CancellationToken ct = default);

    /// <summary>The number of the first record that was changed after it was written, or null if none was.</summary>
    long? FindFirstBrokenRecord();
}

/// <summary>A short report: has anyone changed the log, and what are the latest records?</summary>
public sealed record AuditReport(string Location, int RecordCount, int ApprovalCount, long? FirstBrokenRecord, IReadOnlyList<AuditRecord> Latest)
{
    public bool IsValid => FirstBrokenRecord is null;

    public static AuditReport For(IAuditLog log) => new(
        log.Location,
        log.Records.Count,
        log.Records.Count(record => record.IsApproval),
        log.FindFirstBrokenRecord(),
        log.Records.TakeLast(5).ToList());
}

/// <summary>
/// One decision as the auditor reads it: who decided what, when, and why.
///
/// Take care when changing this record. Its JSON text is what the fingerprint protects, so existing
/// fields must keep their names and order, and a new field must be left out when it is empty.
/// </summary>
public sealed record AuditRecord
{
    public long Seq { get; init; }
    public DateTimeOffset Timestamp { get; init; }
    public required string DocumentId { get; init; }
    public string? VendorId { get; init; }
    public string? InvoiceNumber { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? InvoiceDate { get; init; }

    public decimal? Total { get; init; }
    public string? Currency { get; init; }
    public required string Decision { get; init; }

    /// <summary>"agent" for an automatic decision, or the role that still has to sign off.</summary>
    public required string DecidedBy { get; init; }

    public bool SecondApprover { get; init; }
    public required IReadOnlyList<string> Findings { get; init; }
    public double Confidence { get; init; }
    public required string Reader { get; init; }
    public required string PolicyVersion { get; init; }
    public string? PostingId { get; init; }
    public string? ApprovalQueueId { get; init; }
    public string PrevHash { get; init; } = "";
    public string Hash { get; init; } = "";

    [JsonIgnore]
    public bool IsApproval => Decision == nameof(Domain.Decision.Approve);

    public static AuditRecord For(Invoice invoice, Outcome outcome, string policyVersion) => new()
    {
        Timestamp = DateTimeOffset.UtcNow,
        DocumentId = invoice.Document.Id,
        VendorId = invoice.Match.Vendor.Vendor?.Id,
        InvoiceNumber = invoice.Details.InvoiceNumber,
        InvoiceDate = invoice.Details.InvoiceDate,
        Total = invoice.Details.Total,
        Currency = invoice.Details.Currency,
        Decision = outcome.Decision.ToString(),
        DecidedBy = outcome.Decision == Domain.Decision.Route ? StepTexts.WaitingFor(outcome.Approver) : StepTexts.DecidedByAgent,
        SecondApprover = outcome.SecondApprover,
        Findings = outcome.Findings.Select(finding => $"{finding.RuleId}: {finding.Message}").ToList(),
        Confidence = Math.Round(invoice.Confidence.Overall, 3),
        Reader = invoice.ReadBy,
        PolicyVersion = policyVersion,
        PostingId = invoice.PostingId,
        ApprovalQueueId = invoice.ApprovalQueueId,
    };
}
