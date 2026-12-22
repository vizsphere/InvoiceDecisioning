using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>
/// Step 6, when approved: post the invoice for payment. If the payment system stays down, a person
/// takes over. We never assume that a failed payment worked.
/// </summary>
public sealed class ApproveStep(IPaymentSystem payments) : InvoiceStep("approve")
{
    private const int Attempts = 3;

    protected override async Task RunAsync(Invoice invoice, CancellationToken ct)
    {
        for (var attempt = 1; attempt <= Attempts; attempt++)
        {
            try
            {
                var postingId = payments.Post(invoice);
                invoice.MarkPosted(postingId);
                invoice.AddTrace(StepTexts.Posted(postingId));
                return;
            }
            catch (PaymentSystemUnavailableException)
            {
                Telemetry.ErpFailures.Add(1);
                await Task.Delay(TimeSpan.FromMilliseconds(50 * attempt), ct);
            }
        }

        invoice.MarkPostingFailed(new Finding("R00", FindingTexts.PostingRule,
            FindingTexts.PostingFailed(Attempts), RuleAction.Route));
        invoice.AddTrace(StepTexts.PostingUnavailable);
    }
}
