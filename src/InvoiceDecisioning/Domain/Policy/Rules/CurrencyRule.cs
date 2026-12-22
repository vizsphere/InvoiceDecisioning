namespace InvoiceDecisioning.Domain;

public sealed class CurrencyRule() : ApprovalRule("R08", FindingTexts.CurrencyRule)
{
    public override IEnumerable<Finding> Check(Invoice invoice, ApprovalPolicy policy)
    {
        var currency = invoice.Details.Currency;
        if (currency is not null && !currency.Equals(policy.BaseCurrency, StringComparison.OrdinalIgnoreCase))
            yield return SendToPerson(FindingTexts.ForeignCurrency(currency), ApproverRole.FinanceManager);
    }
}
