namespace InvoiceDecisioning.Domain;

/// <summary>A look-alike supplier name is a common fraud, so the AI model's opinion alone never releases money.</summary>
public sealed class VendorConfirmedRule() : ApprovalRule("R05", FindingTexts.VendorConfirmedRule)
{
    public override IEnumerable<Finding> Check(Invoice invoice, ApprovalPolicy policy)
    {
        var printed = invoice.Details.Supplier;
        var match = invoice.Match.Vendor;

        if (match.Kind == VendorMatchKind.LookAlike)
            yield return SendToPerson(FindingTexts.VendorLooksAlike(printed, match.Candidate?.Name));
        else if (match.Kind == VendorMatchKind.JudgedByModel && !policy.AllowModelConfirmedVendors)
            yield return SendToPerson(FindingTexts.VendorJudgedByModel(printed, match.Vendor?.Name, match.Confidence));
    }
}
