namespace InvoiceDecisioning.Domain;

public sealed class CategoryLimitRule() : ApprovalRule("R11", FindingTexts.CategoryLimitRule)
{
    public override IEnumerable<Finding> Check(Invoice invoice, ApprovalPolicy policy)
    {
        if (invoice.Details is not { Category: { } category, Subtotal: { } net }) yield break;

        if (policy.CategoryLimits.TryGetValue(category, out var limit) && net > limit)
            yield return SendToPerson(FindingTexts.OverCategoryLimit(net, category, limit), ApproverRole.FinanceManager);
    }
}
