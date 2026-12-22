using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>Looks things up in the company's records. It can't change anything.</summary>
public interface ICompanyRecords
{
    IReadOnlyList<Vendor> Vendors { get; }
    PurchaseOrder? FindPurchaseOrder(string? number);
    Budget? FindBudget(string? costCentre);
    DuplicateCheck FindDuplicate(string? vendorId, InvoiceDetails details);
}

/// <summary>Posts approved invoices for payment.</summary>
public interface IPaymentSystem
{
    /// <summary>Returns the posting id. Posting the same invoice again returns the same id, so a retry can't pay twice.</summary>
    string Post(Invoice invoice);
}

public sealed class PaymentSystemUnavailableException(string message) : Exception(message);

/// <summary>Holds the invoices that wait for a person.</summary>
public interface IApprovalQueue
{
    IReadOnlyCollection<ApprovalRequest> Requests { get; }

    /// <summary>Returns the queue id. Adding the same invoice again returns the same id.</summary>
    string Add(Invoice invoice);
}

public sealed record ApprovalRequest(string QueueId, string DocumentId, string? InvoiceNumber, decimal? Total,
    ApproverRole Approver, bool SecondApprover, IReadOnlyList<Finding> Findings);
