namespace InvoiceDecisioning.Domain;

public sealed class RequiredFieldsRule() : ApprovalRule("R01", FindingTexts.RequiredFieldsRule)
{
    public override IEnumerable<Finding> Check(Invoice invoice, ApprovalPolicy policy)
    {
        var details = invoice.Details;
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(details.Supplier)) missing.Add("supplier");
        if (string.IsNullOrWhiteSpace(details.InvoiceNumber)) missing.Add("invoice number");
        if (string.IsNullOrWhiteSpace(details.InvoiceDate)) missing.Add("invoice date");
        if (string.IsNullOrWhiteSpace(details.Currency)) missing.Add("currency");
        if (details.Total is null) missing.Add("total");

        if (missing.Count > 0)
            yield return SendToPerson(FindingTexts.MissingFields(missing));
    }
}
