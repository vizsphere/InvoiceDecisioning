using InvoiceDecisioning.Infrastructure;

namespace InvoiceDecisioning.Tests;

public class FinanceSystemTests
{
    [Fact]
    public void Only_an_approved_invoice_can_be_posted()
    {
        var payments = new InMemoryPaymentSystem(TestData.Records());
        Assert.Throws<InvalidOperationException>(() => payments.Post(TestData.InvoiceForPerson()));
    }

    [Fact]
    public void Posting_again_after_a_lost_answer_pays_once()
    {
        var payments = new InMemoryPaymentSystem(TestData.Records());
        Assert.Equal(payments.Post(TestData.ApprovedInvoice()), payments.Post(TestData.ApprovedInvoice()));
    }

    [Fact]
    public void A_posted_invoice_is_a_duplicate_next_time()
    {
        var records = TestData.Records();
        Assert.False(records.FindDuplicate("V002", TestData.Clean).IsDuplicate);

        new InMemoryPaymentSystem(records).Post(TestData.ApprovedInvoice());

        Assert.True(records.FindDuplicate("V002", TestData.Clean).IsDuplicate);
    }

    [Fact]
    public void Queueing_the_same_invoice_twice_creates_one_request()
    {
        var queue = new InMemoryApprovalQueue();
        Assert.Equal(queue.Add(TestData.InvoiceForPerson()), queue.Add(TestData.InvoiceForPerson()));
        Assert.Single(queue.Requests);
    }
}
