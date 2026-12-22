namespace InvoiceDecisioning.Domain;

/// <summary>
/// Applies the approval rules to an invoice. No AI is involved, so the same facts always give the
/// same decision. The rule ids match docs/02-approval-rules.md.
/// </summary>
public sealed class RuleBook(ApprovalPolicy policy)
{
    /// <summary>Can we trust what was read?</summary>
    private static readonly ApprovalRule[] ReadingRules =
    [
        new RequiredFieldsRule(),       // R01
        new ReadingConfidenceRule(),    // R02
    ];

    /// <summary>May the invoice be paid?</summary>
    private static readonly ApprovalRule[] PaymentRules =
    [
        new SuspiciousTextRule(),       // R03
        new VendorStatusRule(),         // R04
        new VendorConfirmedRule(),      // R05
        new DuplicateRule(),            // R06
        new BlockedCategoryRule(),      // R07
        new CurrencyRule(),             // R08
        new PurchaseOrderRule(),        // R09
        new VatRule(),                  // R10
        new CategoryLimitRule(),        // R11
        new BudgetRule(),               // R12
        new ApprovalAuthorityRule(),    // R13
    ];

    public ApprovalPolicy Policy { get; } = policy;

    /// <summary>For an invoice we couldn't read well: explains what to check. No payment rule runs.</summary>
    public Outcome ReviewUnreadable(Invoice invoice) => Apply(ReadingRules, invoice);

    public Outcome Review(Invoice invoice) => Apply([.. ReadingRules, .. PaymentRules], invoice);

    private Outcome Apply(IEnumerable<ApprovalRule> rules, Invoice invoice) =>
        Outcome.From(rules.SelectMany(rule => rule.Check(invoice, Policy)).ToList());
}
