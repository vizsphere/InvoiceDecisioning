using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Infrastructure;

/// <summary>
/// Stands in for the finance system's records: vendors, purchase orders, budgets and paid invoices.
/// They are loaded from data/reference/reference-data.json. Replace this class to use a real system.
/// </summary>
public sealed class CompanyRecords(CompanyRecordsFile file) : ICompanyRecords
{
    private readonly List<PaidInvoice> _paidInvoices = [.. file.PaidInvoices];

    public IReadOnlyList<Vendor> Vendors => file.Vendors;

    public PurchaseOrder? FindPurchaseOrder(string? number) =>
        file.PurchaseOrders.FirstOrDefault(order => SameText(order.Number, number));

    public Budget? FindBudget(string? costCentre) =>
        file.Budgets.FirstOrDefault(budget => SameText(budget.CostCentre, costCentre));

    /// <summary>A duplicate has the same invoice number, or the same amount and date under a new number.</summary>
    public DuplicateCheck FindDuplicate(string? vendorId, InvoiceDetails details)
    {
        var paidToVendor = _paidInvoices.Where(paid => paid.VendorId == vendorId).ToList();

        var sameNumber = paidToVendor.FirstOrDefault(paid => SameText(paid.InvoiceNumber, details.InvoiceNumber));
        if (sameNumber is not null)
            return new DuplicateCheck(true, FindingTexts.AlreadyPaid(sameNumber));

        var sameAmountAndDate = paidToVendor.FirstOrDefault(paid => paid.Total == details.Total && paid.Date == details.InvoiceDate);
        if (sameAmountAndDate is not null)
            return new DuplicateCheck(true, FindingTexts.SameAsPaid(sameAmountAndDate));

        return DuplicateCheck.Clear;
    }

    /// <summary>Remembers a new payment, so the next invoice sees the smaller budget and order.</summary>
    public void AddPayment(string vendorId, InvoiceDetails details)
    {
        var net = details.Subtotal ?? 0;
        _paidInvoices.Add(new PaidInvoice(vendorId, details.InvoiceNumber!, details.Total ?? 0, details.InvoiceDate ?? ""));
        FindPurchaseOrder(details.PoNumber)?.AddInvoice(net);
        FindBudget(details.CostCentre)?.Spend(net);
    }

    /// <summary>
    /// Adds the invoices approved in earlier runs, so duplicates are caught after a restart. Invoices
    /// sent to a person are left out, because the audit log doesn't say what the person decided.
    /// </summary>
    public void RestorePayments(IEnumerable<AuditRecord> earlierDecisions)
    {
        foreach (var record in earlierDecisions.Where(record => record.IsApproval))
        {
            if (record is not { VendorId: { } vendorId, InvoiceNumber: { } number }) continue;

            var alreadyKnown = _paidInvoices.Any(paid => paid.VendorId == vendorId && SameText(paid.InvoiceNumber, number));
            if (!alreadyKnown)
                _paidInvoices.Add(new PaidInvoice(vendorId, number, record.Total ?? 0, record.InvoiceDate ?? ""));
        }
    }

    private static bool SameText(string known, string? printed) =>
        printed is not null && known.Replace(" ", "").Equals(printed.Replace(" ", ""), StringComparison.OrdinalIgnoreCase);
}

/// <summary>The shape of reference-data.json.</summary>
public sealed record CompanyRecordsFile(
    IReadOnlyList<Vendor> Vendors,
    IReadOnlyList<PurchaseOrder> PurchaseOrders,
    IReadOnlyList<Budget> Budgets,
    IReadOnlyList<PaidInvoice> PaidInvoices);
