using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Tests;

/// <summary>An invoice refuses changes that would be unsafe.</summary>
public class InvoiceTests
{
    [Fact]
    public void An_invoice_sent_to_a_person_cannot_be_posted() =>
        Assert.Throws<InvalidOperationException>(() => TestData.InvoiceForPerson().MarkPosted("ERP-1"));

    [Fact]
    public void An_invoice_that_is_not_decided_cannot_be_posted() =>
        Assert.Throws<InvalidOperationException>(() => TestData.ReadyInvoice().MarkPosted("ERP-1"));

    [Fact]
    public void An_invoice_can_be_posted_only_once()
    {
        var invoice = TestData.ApprovedInvoice();
        invoice.MarkPosted("ERP-1");
        Assert.Throws<InvalidOperationException>(() => invoice.MarkPosted("ERP-2"));
    }

    [Fact]
    public void A_decision_cannot_be_replaced() =>
        Assert.Throws<InvalidOperationException>(() => TestData.InvoiceForPerson().Decide(Outcome.From([])));

    [Fact]
    public void The_details_cannot_change_after_the_decision() =>
        Assert.Throws<InvalidOperationException>(() =>
            TestData.ApprovedInvoice().RecordReading(TestData.Clean with { Total = 1 }, ReadingConfidence.None, "test"));

    [Fact]
    public void An_approved_invoice_cannot_join_the_approval_queue() =>
        Assert.Throws<InvalidOperationException>(() => TestData.ApprovedInvoice().MarkQueued("APQ-1"));

    [Fact]
    public void An_invoice_cannot_be_recorded_before_it_is_decided() =>
        Assert.Throws<InvalidOperationException>(() => TestData.ReadyInvoice().MarkAudited(new AuditStamp(0, "hash")));

    [Fact]
    public void A_decision_is_recorded_only_once()
    {
        var invoice = TestData.ApprovedInvoice();
        invoice.MarkAudited(new AuditStamp(0, "hash"));
        Assert.Throws<InvalidOperationException>(() => invoice.MarkAudited(new AuditStamp(1, "hash")));
    }
}
