using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;
using InvoiceDecisioning.Infrastructure;

namespace InvoiceDecisioning.Tests;

/// <summary>Whole invoices, from document to audit record.</summary>
public class InvoiceDeciderTests
{
    private const string CleanSample = "INV-01-clean-office-supplies";

    private static void AssertDuplicate(DecisionResult result)
    {
        Assert.Equal(Decision.Route, result.Decision);
        Assert.Null(result.PostingId);
        Assert.Contains(result.Findings, finding => finding.RuleId == "R06");
    }

    [Fact]
    public async Task A_clean_invoice_is_approved_posted_and_recorded()
    {
        var app = await TestApp.StartAsync();
        var result = await app.DecideAsync(CleanSample);

        Assert.Equal(Decision.Approve, result.Decision);
        Assert.StartsWith("ERP-", result.PostingId);
        Assert.Single(app.Get<IAuditLog>().Records);
    }

    [Fact]
    public async Task The_same_invoice_twice_is_a_duplicate()
    {
        var app = await TestApp.StartAsync();
        await app.DecideAsync(CleanSample);
        AssertDuplicate(await app.DecideAsync(CleanSample));
    }

    [Fact]
    public async Task An_invoice_approved_before_a_restart_is_a_duplicate()
    {
        var storage = new InMemoryAuditStorage();   // this is what survives a restart
        var first = await (await TestApp.StartAsync(storage)).DecideAsync(CleanSample);
        var afterRestart = await (await TestApp.StartAsync(storage)).DecideAsync(CleanSample);

        Assert.Equal(Decision.Approve, first.Decision);
        AssertDuplicate(afterRestart);
    }

    [Fact]
    public async Task A_copy_with_a_new_number_is_a_duplicate_after_a_restart()
    {
        var storage = new InMemoryAuditStorage();
        var original = TestData.Document(CleanSample);
        await (await TestApp.StartAsync(storage)).DecideAsync(original);

        var copy = original with { Text = original.Text.Replace("OF-8120", "OF-8120-A") };
        AssertDuplicate(await (await TestApp.StartAsync(storage)).DecideAsync(copy));
    }

    [Fact]
    public async Task An_invoice_only_sent_to_a_person_does_not_count_as_paid()
    {
        const string largeInvoice = "INV-04-software-licences-mid-value";
        var storage = new InMemoryAuditStorage();
        await (await TestApp.StartAsync(storage)).DecideAsync(largeInvoice);

        var afterRestart = await (await TestApp.StartAsync(storage)).DecideAsync(largeInvoice);
        Assert.DoesNotContain(afterRestart.Findings, finding => finding.RuleId == "R06");
    }

    [Fact]
    public async Task A_misread_scan_goes_straight_to_a_person()
    {
        var result = await (await TestApp.StartAsync()).DecideAsync("INV-11-faint-scan-misread");

        Assert.Equal(Decision.Route, result.Decision);
        Assert.NotNull(result.ApprovalQueueId);
        Assert.DoesNotContain(result.Trace, step => step.StartsWith("policy"));   // the payment rules never ran
    }

    [Fact]
    public async Task When_the_payment_system_stays_down_a_person_takes_over()
    {
        var app = await TestApp.StartAsync();
        ((InMemoryPaymentSystem)app.Get<IPaymentSystem>()).CallsToFail = 5;
        var result = await app.DecideAsync(CleanSample);

        Assert.Equal(Decision.Route, result.Decision);
        Assert.Null(result.PostingId);
        Assert.Contains(result.Findings, finding => finding.RuleId == "R00");
    }

    [Fact]
    public async Task A_short_payment_system_problem_is_retried()
    {
        var app = await TestApp.StartAsync();
        ((InMemoryPaymentSystem)app.Get<IPaymentSystem>()).CallsToFail = 1;
        Assert.Equal(Decision.Approve, (await app.DecideAsync(CleanSample)).Decision);
    }

    [Fact]
    public async Task A_batch_decides_every_invoice_in_the_folder()
    {
        var app = await TestApp.StartAsync();
        var results = await app.Get<BatchDecider>().DecideAllAsync(app.Get<IDocumentStore>().List());

        Assert.Equal(25, results.Count);
        Assert.Equal(25, app.Get<IAuditLog>().Records.Count);
    }
}
