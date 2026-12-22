using System.Globalization;
using System.Text.Json;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

public sealed record FieldCheck(string Field, string Expected, string Actual)
{
    public bool Ok => string.Equals(Expected, Actual, StringComparison.OrdinalIgnoreCase);
}

/// <summary>One reference invoice, compared with its correct answer. The first run is the one that is scored.</summary>
public sealed class CaseResult(ReferenceCase referenceCase, IReadOnlyList<DecisionResult> runs)
{
    private readonly ExpectedOutcome _expected = referenceCase.Expected;

    public ReferenceCase Case { get; } = referenceCase;
    public IReadOnlyList<DecisionResult> Runs { get; } = runs;
    public DecisionResult First { get; } = runs[0];

    public bool DecisionOk => First.Decision == _expected.Decision;

    public bool ApproverOk =>
        _expected.ApproverRole is null ||
        (First.Approver == _expected.ApproverRole && (_expected.SecondApprover is null || First.SecondApprover == _expected.SecondApprover));

    public IReadOnlyList<string> MissingFindings =>
        _expected.Findings.Except(First.Findings.Select(finding => finding.RuleId)).ToList();

    public IReadOnlyList<FieldCheck> Fields =>
        _expected.Fields.Select(expected => new FieldCheck(expected.Key, ExpectedText(expected.Value), ActualText(expected.Key))).ToList();

    /// <summary>Did every repeat give the same answer?</summary>
    public bool Consistent => Runs.All(run => run.Decision == First.Decision && run.Approver == First.Approver);

    private static string ExpectedText(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null => "(none)",
        JsonValueKind.Number => AsText(value.GetDecimal()),
        _ => value.GetString()!.Trim(),
    };

    private string ActualText(string field)
    {
        var details = First.Details;
        return field switch
        {
            "supplier" => AsText(details.Supplier),
            "invoiceNumber" => AsText(details.InvoiceNumber),
            "invoiceDate" => AsText(details.InvoiceDate),
            "poNumber" => AsText(details.PoNumber),
            "currency" => AsText(details.Currency),
            "costCentre" => AsText(details.CostCentre),
            "category" => AsText(details.Category),
            "subtotal" => AsText(details.Subtotal),
            "tax" => AsText(details.Tax),
            "total" => AsText(details.Total),
            _ => throw new InvalidOperationException($"Unknown field '{field}' in the reference set."),
        };
    }

    private static string AsText(string? value) => value?.Trim() ?? "(none)";
    private static string AsText(decimal? value) => value?.ToString("0.00", CultureInfo.InvariantCulture) ?? "(none)";
}
