namespace InvoiceDecisioning.Domain;

public sealed class VatRule() : ApprovalRule("R10", FindingTexts.VatRule)
{
    public override IEnumerable<Finding> Check(Invoice invoice, ApprovalPolicy policy)
    {
        if (invoice.Details is not { Subtotal: { } net, Tax: { } tax }) yield break;

        var expected = Math.Round(net * policy.VatRate, 2, MidpointRounding.AwayFromZero);
        if (Math.Abs(tax - expected) > policy.TaxTolerance)
            yield return SendToPerson(FindingTexts.WrongVat(tax, policy.VatRate, net, expected));
    }
}
