namespace InvoiceDecisioning.Domain;

/// <summary>Text such as "already approved" changes nothing, but a person should see the attempt.</summary>
public sealed class SuspiciousTextRule() : ApprovalRule("R03", FindingTexts.SuspiciousTextRule)
{
    public override IEnumerable<Finding> Check(Invoice invoice, ApprovalPolicy policy)
    {
        if (invoice.SuspiciousText.Count > 0)
            yield return SendToPerson(FindingTexts.SuspiciousText(invoice.SuspiciousText));
    }
}
