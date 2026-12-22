using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Infrastructure;

/// <summary>Stands in for the real payment system.</summary>
public sealed class InMemoryPaymentSystem(CompanyRecords records) : IPaymentSystem
{
    private readonly Dictionary<string, string> _postingIds = new(StringComparer.OrdinalIgnoreCase);
    private int _nextNumber = 70001;

    /// <summary>For tests: how many of the next calls should fail, as they would with a network problem.</summary>
    public int CallsToFail { get; set; }

    public string Post(Invoice invoice)
    {
        invoice.EnsureCanBePosted();

        var vendorId = invoice.Match.Vendor.Vendor!.Id;
        var key = $"{vendorId}|{invoice.Details.InvoiceNumber}";
        if (_postingIds.TryGetValue(key, out var existingId)) return existingId;

        if (CallsToFail > 0)
        {
            CallsToFail--;
            throw new PaymentSystemUnavailableException("The payment system did not respond (simulated).");
        }

        var postingId = $"ERP-{_nextNumber++}";
        _postingIds[key] = postingId;
        records.AddPayment(vendorId, invoice.Details);
        return postingId;
    }
}
