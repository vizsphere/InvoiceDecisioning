namespace InvoiceDecisioning.Domain;

public sealed class DuplicateRule() : ApprovalRule("R06", FindingTexts.DuplicateRule)
{
    public override IEnumerable<Finding> Check(Invoice invoice, ApprovalPolicy policy)
    {
        if (invoice.Match.Duplicate.IsDuplicate)
            yield return SendToPerson(FindingTexts.PossibleDuplicate(invoice.Match.Duplicate.Detail));
    }
}
