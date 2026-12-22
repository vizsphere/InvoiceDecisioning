using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>Step 4: find the vendor, purchase order, budget and any earlier payment.</summary>
public sealed class MatchStep(VendorMatcher vendors, ICompanyRecords records, IProgress<string> progress) : InvoiceStep("match")
{
    protected override async Task RunAsync(Invoice invoice, CancellationToken ct)
    {
        progress.Report(StepTexts.CheckingRecords);

        var details = invoice.Details;
        var vendor = await vendors.MatchAsync(details.Supplier, ct);
        var duplicate = records.FindDuplicate(vendor.Vendor?.Id, details);

        invoice.RecordMatch(new CompanyMatch(
            vendor,
            records.FindPurchaseOrder(details.PoNumber),
            records.FindBudget(details.CostCentre),
            duplicate));

        invoice.AddTrace(StepTexts.Matched(vendor.Note, duplicate.IsDuplicate));
    }
}
