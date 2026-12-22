namespace InvoiceDecisioning.Domain;

/// <summary>One row of the approval table: totals up to this amount need this role.</summary>
public sealed record ApprovalBand(decimal? UpTo, ApproverRole Role, bool SecondApprover);

/// <summary>
/// The company's limits, loaded from data/policy/approval-policy.json. Finance owns the numbers and
/// the rules apply them. See docs/01-company-invoice-policy.md for the policy in plain words.
/// </summary>
public sealed record ApprovalPolicy
{
    public string Company { get; init; } = "VizSphere";
    public string? Website { get; init; }
    public string Version { get; init; } = "unversioned";
    public string BaseCurrency { get; init; } = "GBP";

    /// <summary>A clean invoice up to this total (including VAT) is approved with no person involved.</summary>
    public decimal AutoApproveLimit { get; init; } = 5000m;
    public IReadOnlyList<ApprovalBand> ApprovalMatrix { get; init; } = [];

    public double ExtractionConfidenceFloor { get; init; } = 0.80;
    public double VendorMatchConfidenceFloor { get; init; } = 0.85;

    /// <summary>
    /// May a supplier that only the AI model recognised be paid without a person? Off by default,
    /// because a model once matched a look-alike company with high confidence.
    /// </summary>
    public bool AllowModelConfirmedVendors { get; init; }

    public decimal PurchaseOrderRequiredAbove { get; init; } = 1000m;
    public decimal PurchaseOrderTolerancePercent { get; init; } = 2m;
    public decimal PurchaseOrderToleranceMinimum { get; init; } = 50m;

    public decimal VatRate { get; init; } = 0.20m;
    public decimal TaxTolerance { get; init; } = 1.00m;

    public IReadOnlyList<string> BlockedCategories { get; init; } = [];
    public IReadOnlyDictionary<string, decimal> CategoryLimits { get; init; } = new Dictionary<string, decimal>();

    public ApprovalBand BandFor(decimal total) =>
        ApprovalMatrix.OrderBy(band => band.UpTo ?? decimal.MaxValue).First(band => band.UpTo is null || total <= band.UpTo);
}
