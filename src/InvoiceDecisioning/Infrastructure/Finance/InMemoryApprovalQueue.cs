using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Infrastructure;

/// <summary>Stands in for the real approval system.</summary>
public sealed class InMemoryApprovalQueue : IApprovalQueue
{
    private readonly Dictionary<string, ApprovalRequest> _requests = new(StringComparer.OrdinalIgnoreCase);
    private int _nextNumber = 501;

    public IReadOnlyCollection<ApprovalRequest> Requests => _requests.Values;

    public string Add(Invoice invoice)
    {
        var details = invoice.Details;
        var key = $"{invoice.Match.Vendor.Vendor?.Id ?? details.Supplier}|{details.InvoiceNumber ?? invoice.Document.Id}";
        if (_requests.TryGetValue(key, out var existing)) return existing.QueueId;

        var outcome = invoice.Outcome!;
        var request = new ApprovalRequest($"APQ-{_nextNumber++}", invoice.Document.Id, details.InvoiceNumber, details.Total,
            outcome.Approver, outcome.SecondApprover, outcome.Findings);
        _requests[key] = request;
        return request.QueueId;
    }
}
