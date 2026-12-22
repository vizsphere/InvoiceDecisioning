namespace InvoiceDecisioning.Domain;

/// <summary>
/// WHAT happened to an invoice: the trace of the steps, the live status line, and the final decision.
/// To change the wording, change it here.
/// </summary>
public static class StepTexts
{
    // ── The trace: one line for each step ──
    public static string Ingested(InvoiceDocument document, bool suspicious) =>
        $"ingest: {document.Source.ToString().ToLowerInvariant()}, {document.Text.Length} chars{(suspicious ? ", instruction-like text found" : "")}";

    public static string Extracted(string readBy, bool crossChecked) => $"extract: {readBy}{(crossChecked ? " + parser cross-check" : "")}";

    public static string ReadingTrusted(double confidence) => $"verify: confidence {confidence:0.00}";
    public static string ReadingNotTrusted(double confidence, double floor, IEnumerable<string> notes) =>
        $"verify: confidence {confidence:0.00} < {floor:0.00} → person ({string.Join("; ", notes)})";

    public static string Matched(string vendorNote, bool isDuplicate) =>
        $"match: vendor {vendorNote}; ledger_lookup {(isDuplicate ? "found a match" : "clear")}";

    public const string AllRulesPass = "policy: all rules pass → approve";
    public static string RulesFired(IEnumerable<string> ruleIds, Decision decision) =>
        $"policy: {string.Join(", ", ruleIds)} → {decision.ToString().ToLowerInvariant()}";

    public static string Posted(string postingId) => $"approve: post_to_erp → {postingId}";
    public const string PostingUnavailable = "approve: ERP unavailable → person";
    public const string Denied = "deny: recorded, nothing posted";
    public static string Queued(string queueId, Outcome outcome) =>
        $"route: enqueue_for_approval → {queueId} for {outcome.Approver}{(outcome.SecondApprover ? " + second approver" : "")}";
    public static string Audited(long sequence, string hash) => $"audit: record #{sequence}, {hash[..12]}…";

    // ── How the vendor was found (part of the "match" line) ──
    public const string NoSupplierName = "no supplier name";
    public const string VendorNotFound = "not in the vendor master";
    public static string FoundByName(Vendor vendor) => $"{vendor.Id} by name";
    public static string FoundByAlias(Vendor vendor) => $"{vendor.Id} by alias";
    public static string JudgedSame(Vendor vendor, double confidence, string reason) => $"{vendor.Id} judged same company ({confidence:0.00}): {reason}";
    public static string NotConfirmed(Vendor vendor, double confidence, string reason) => $"look-alike of {vendor.Id}, not confirmed ({confidence:0.00}): {reason}";
    public const string UnreadableOpinion = "the model's reply could not be read";

    // ── The live status line ──
    public const string ReadingFeed = "reading the structured feed";
    public static string ReadingWith(string reader) => $"reading the invoice with {reader}";
    public const string CheckingRecords = "checking supplier, purchase order, budget and paid invoices";
    public const string ApplyingRules = "applying the approval rules";

    // ── Who read it and who decided it ──
    public const string NothingToRead = "nothing to read";
    public const string ReadByParser = "feed: layout parser";
    public const string DecidedByAgent = "agent";
    public static string WaitingFor(ApproverRole approver) => $"pending: {approver}";

    // ── The final decision, as shown on the screen ──
    public static string FinalApproved(string? postingId) => $"approved automatically, posted as {postingId}";
    public const string FinalDenied = "denied";
    public static string FinalSentToPerson(ApproverRole approver, bool secondApprover, string? queueId) =>
        $"sent to {approver}{(secondApprover ? " + a second approver" : "")} ({queueId})";
}
