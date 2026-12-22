namespace InvoiceDecisioning.Domain;

public sealed class VendorStatusRule() : ApprovalRule("R04", FindingTexts.VendorStatusRule)
{
    public override IEnumerable<Finding> Check(Invoice invoice, ApprovalPolicy policy)
    {
        var match = invoice.Match.Vendor;

        if (match.Kind == VendorMatchKind.Unknown)
            yield return SendToPerson(FindingTexts.VendorUnknown(invoice.Details.Supplier));
        else if (match.Vendor is { Status: VendorStatus.Blocked } blocked)
            yield return Reject(FindingTexts.VendorBlocked(blocked));
        else if (match.Vendor is { Status: VendorStatus.OnHold } onHold)
            yield return SendToPerson(FindingTexts.VendorOnHold(onHold));
    }
}
