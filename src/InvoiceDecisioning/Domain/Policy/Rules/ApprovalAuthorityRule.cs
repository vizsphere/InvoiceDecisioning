namespace InvoiceDecisioning.Domain;

/// <summary>Above the automatic limit, the approval table says who signs off.</summary>
public sealed class ApprovalAuthorityRule() : ApprovalRule("R13", FindingTexts.ApprovalAuthorityRule)
{
    public override IEnumerable<Finding> Check(Invoice invoice, ApprovalPolicy policy)
    {
        if (invoice.Details.Total is not { } total || total <= policy.AutoApproveLimit) yield break;

        var band = policy.BandFor(total);
        var message = FindingTexts.AboveAutomaticLimit(total, policy.AutoApproveLimit, band);
        yield return SendToPerson(message, band.Role) with { NeedsSecondApprover = band.SecondApprover };
    }
}
