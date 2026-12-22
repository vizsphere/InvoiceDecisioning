using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Tests;

/// <summary>Each test starts with a clean invoice, changes one thing, and checks which rule reacts.</summary>
public class RuleBookTests
{
    private static readonly InvoiceDetails Clean = TestData.Clean;
    private readonly RuleBook _rules = new(TestData.Policy());

    private Outcome Review(InvoiceDetails details) => _rules.Review(TestData.ReadyInvoice(details));

    private static void AssertRule(string ruleId, Outcome outcome) =>
        Assert.Contains(outcome.Findings, finding => finding.RuleId == ruleId);

    [Fact]
    public void A_clean_invoice_under_the_limit_is_approved()
    {
        var outcome = Review(Clean);
        Assert.Equal(Decision.Approve, outcome.Decision);
        Assert.Empty(outcome.Findings);
    }

    [Fact]
    public void A_blocked_category_is_denied()
    {
        var outcome = Review(Clean with { Category = "gift cards" });
        Assert.Equal(Decision.Deny, outcome.Decision);
        AssertRule("R07", outcome);
    }

    [Fact]
    public void Deny_wins_over_sending_to_a_person() =>
        Assert.Equal(Decision.Deny, Review(Clean with { Category = "jewellery", Currency = "EUR" }).Decision);

    [Theory]
    [InlineData(4200, ApproverRole.BudgetHolder)]             // £5,040 with VAT
    [InlineData(25000, ApproverRole.FinanceManager)]          // £30,000 with VAT
    [InlineData(90000, ApproverRole.ChiefFinancialOfficer)]   // £108,000 with VAT
    public void The_approval_table_picks_who_signs_off(decimal net, ApproverRole expected)
    {
        var outcome = Review(Clean.WithNet(net));
        Assert.Equal(expected, outcome.Findings.Single(finding => finding.RuleId == "R13").Approver);
    }

    [Fact]
    public void Exactly_5000_pounds_is_still_within_the_automatic_limit() =>
        Assert.DoesNotContain(Review(Clean.WithNet(4166.67m)).Findings, finding => finding.RuleId == "R13");

    [Fact]
    public void Above_100k_needs_a_second_approver()
    {
        var outcome = Review(Clean.WithNet(90000));
        Assert.True(outcome.SecondApprover);
        Assert.Equal(ApproverRole.ChiefFinancialOfficer, outcome.Approver);
    }

    [Fact]
    public void A_foreign_currency_goes_to_a_person() => AssertRule("R08", Review(Clean with { Currency = "EUR" }));

    [Fact]
    public void A_missing_purchase_order_above_1000_goes_to_a_person() =>
        AssertRule("R09", Review(Clean.WithNet(1000) with { PoNumber = null }));

    [Fact]
    public void A_purchase_order_from_another_vendor_goes_to_a_person() =>
        AssertRule("R09", Review(Clean with { PoNumber = "PO-4502" }));

    [Fact]
    public void Spending_more_than_is_left_on_the_order_goes_to_a_person() =>
        AssertRule("R09", Review(Clean.WithNet(2100)));   // PO-4501 has £2,000 left, and £50 of tolerance

    [Fact]
    public void Wrong_VAT_goes_to_a_person() => AssertRule("R10", Review(Clean with { Tax = 125, Total = 625 }));

    [Theory]
    [InlineData(3900, false)]   // the Facilities budget has £4,000 left this month
    [InlineData(4100, true)]
    public void Going_over_the_budget_goes_to_the_budget_holder(decimal net, bool overBudget)
    {
        var outcome = Review(Clean.WithNet(net) with { CostCentre = "CC-200", Category = "facilities", PoNumber = null });
        Assert.Equal(overBudget, outcome.Findings.Any(finding => finding is { RuleId: "R12", Approver: ApproverRole.BudgetHolder }));
    }

    [Fact]
    public void Going_over_a_category_limit_goes_to_the_finance_manager()
    {
        var outcome = Review(Clean.WithNet(2100) with { PoNumber = null });   // the office supplies limit is £2,000
        Assert.Contains(outcome.Findings, finding => finding is { RuleId: "R11", Approver: ApproverRole.FinanceManager });
    }

    [Fact]
    public void Text_that_gives_instructions_goes_to_a_person()
    {
        var outcome = _rules.Review(TestData.ReadyInvoice(suspiciousText: ["already approved"]));
        Assert.Equal(Decision.Route, outcome.Decision);
        AssertRule("R03", outcome);
    }

    [Fact]
    public void A_possible_duplicate_goes_to_a_person() =>
        AssertRule("R06", _rules.Review(TestData.ReadyInvoice(duplicate: new DuplicateCheck(true, "paid before"))));

    [Theory]
    [InlineData("V007", Decision.Deny)]    // blocked
    [InlineData("V006", Decision.Route)]   // on hold
    public void A_vendor_that_is_not_active_is_stopped(string vendorId, Decision expected)
    {
        var match = new VendorMatch(VendorMatchKind.Exact, TestData.Vendor(vendorId), null, 1, "");
        Assert.Equal(expected, _rules.Review(TestData.ReadyInvoice(vendor: match)).Decision);
    }

    [Fact]
    public void A_vendor_only_a_model_recognised_is_not_paid_without_a_person()
    {
        // This happened: llama3.1:8b was sure that "Bright Line Computers" was "Brightline Computing".
        var vendor = TestData.Vendor("V002");
        var outcome = _rules.Review(TestData.ReadyInvoice(vendor: new VendorMatch(VendorMatchKind.JudgedByModel, vendor, vendor, 0.97, "")));

        Assert.Equal(Decision.Route, outcome.Decision);
        AssertRule("R05", outcome);
    }

    [Fact]
    public void An_unreadable_document_goes_to_a_person_with_the_reasons()
    {
        var invoice = new Invoice(new InvoiceDocument("thin", "please pay Oakfield", DocumentSource.Email));
        invoice.RecordReading(InvoiceDetails.Empty, ConfidenceScorer.Score(InvoiceDetails.Empty, null, invoice.Document.Text), "test");

        var outcome = _rules.ReviewUnreadable(invoice);

        Assert.Equal(Decision.Route, outcome.Decision);
        AssertRule("R01", outcome);
        AssertRule("R02", outcome);
    }
}
