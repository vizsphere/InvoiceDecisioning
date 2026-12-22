namespace InvoiceDecisioning.Domain;

public sealed class BudgetRule() : ApprovalRule("R12", FindingTexts.BudgetRule)
{
    public override IEnumerable<Finding> Check(Invoice invoice, ApprovalPolicy policy)
    {
        var details = invoice.Details;
        var budget = invoice.Match.Budget;

        if (string.IsNullOrWhiteSpace(details.CostCentre))
            yield return SendToPerson(FindingTexts.NoCostCentre);
        else if (budget is null)
            yield return SendToPerson(FindingTexts.UnknownCostCentre(details.CostCentre));
        else if (details.Subtotal is { } net && net > budget.Remaining)
            yield return SendToPerson(FindingTexts.OverBudget(net, budget), ApproverRole.BudgetHolder);
    }
}
